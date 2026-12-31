using System.Data;
using System.Globalization;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Mandai.Api.Models;
using Mandai.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace Mandai.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/payments")]
public sealed class PaymentsController(
    SqlDatabase db,
    AccessService access,
    Market2ReceiptPricingService market2ReceiptPricing,
    CustomerPtnLookupService customerPtnLookup,
    ReceiptFieldConfigurationService receiptFieldConfiguration,
    IRequestIdempotencyService requestIdempotency,
    ReceiptFinancialSummaryService receiptFinancialSummary,
    IConfiguration configuration,
    IHttpClientFactory clients) : ControllerBase
{
    [HttpPost("orders")]
    [ProducesResponseType(typeof(PaymentOrderDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateOrder(
        CreateReceiptRequest draft,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        if (!await access.CanCreateReceiptAsync(User, cancellationToken))
            return Forbid();
        if (!RequestIdempotencyService.IsValidKey(idempotencyKey))
            return BadRequest(new ApiError("idempotency_key_required",
                "A valid Idempotency-Key header is required."));
        var keyId = configuration["Razorpay:KeyId"];
        var keySecret = configuration["Razorpay:KeySecret"];
        if (string.IsNullOrWhiteSpace(keyId) || string.IsNullOrWhiteSpace(keySecret))
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new ApiError("payment_unavailable", "Razorpay credentials are not configured."));

        if (string.IsNullOrWhiteSpace(draft.CustomerName) ||
            draft.CustomerName.Trim().Length > 150 ||
            OtpService.NormalizeMobile(draft.CustomerMobile).Length != 10 ||
            (draft.PtnNumber?.Trim().Length ?? 0) > 30 ||
            (draft.PropertyNumber?.Trim().Length ?? 0) > 30 ||
            (draft.ApplicantAddress?.Trim().Length ?? 0) > 500 ||
            (draft.BusinessType?.Trim().Length ?? 0) > 150 ||
            (draft.Particulars?.Trim().Length ?? 0) > 300 ||
            !ReceiptPricing.IsValidBaseAmount(draft.BaseAmount))
            return BadRequest(new ApiError("invalid_receipt", "Customer and receipt fields are invalid."));
        if (!await access.CanAccessMarketAsync(User, draft.MarketId, cancellationToken))
            return Forbid();
        if (!draft.PethId.HasValue ||
            await db.ScalarAsync<int>(
                "SELECT COUNT(*) FROM dbo.PethMaster WHERE PethId=@Id AND IsActive=1",
                command => command.Parameters.Add("@Id", SqlDbType.Int).Value = (object?)draft.PethId ?? DBNull.Value,
                cancellationToken: cancellationToken) != 1)
            return BadRequest(new ApiError("peth_required", "Select an active Peth."));
        if (draft.ZoneId.HasValue &&
            await db.ScalarAsync<int>(
                "SELECT COUNT(*) FROM dbo.ZoneMaster WHERE ZoneId=@Id AND IsActive=1",
                command => command.Parameters.Add("@Id", SqlDbType.Int).Value = draft.ZoneId.Value,
                cancellationToken: cancellationToken) != 1)
            return BadRequest(new ApiError("zone_inactive", "Select an active Zone or leave it blank."));

        var userId = AccessService.UserId(User);
        var types = await db.QueryAsync<(string Name, decimal? Base, decimal? Cgst, decimal? Sgst, int? AccountHead)>(
            @"SELECT TypeName,FixedBaseAmount,FixedCGSTAmount,FixedSGSTAmount,FixedAccountHeadId
              FROM dbo.ReceiptTypes WHERE ReceiptTypeId=@Id AND IsActive=1",
            reader => (reader.GetString(0), reader.IsDBNull(1) ? null : reader.GetDecimal(1),
                reader.IsDBNull(2) ? null : reader.GetDecimal(2), reader.IsDBNull(3) ? null : reader.GetDecimal(3),
                reader.IsDBNull(4) ? null : reader.GetInt32(4)),
            command => command.Parameters.Add("@Id", SqlDbType.Int).Value = draft.ReceiptTypeId,
            cancellationToken: cancellationToken);
        if (types.Count == 0 || !await access.CanViewTypeAsync(User, types[0].Name, cancellationToken))
            return Forbid();
        var type = types[0];
        var typeKey = type.Name.Trim().ToLowerInvariant();
        var isPheri = AccessService.IsPheriType(typeKey);
        var fieldError = await receiptFieldConfiguration.ValidateRequiredAsync(
            draft, type.Name, "Razorpay", cancellationToken);
        if (fieldError is not null) return UnprocessableEntity(fieldError);
        var ptnError = await customerPtnLookup.ValidateReceiptAsync(
            draft, type.Name, true, cancellationToken);
        if (ptnError is not null) return UnprocessableEntity(ptnError);
        if (isPheri && (string.IsNullOrWhiteSpace(draft.ApplicantAddress) ||
            string.IsNullOrWhiteSpace(draft.BusinessType) || string.IsNullOrWhiteSpace(draft.Particulars) ||
            draft.LicenseValidFrom is null || type.AccountHead is null))
            return UnprocessableEntity(new ApiError("pheri_details_required",
                "Pheri Parvana requires applicant address, business type, particulars, validity date, and configured account head."));

        var marketActive = await db.ScalarAsync<int>(
            "SELECT COUNT(*) FROM dbo.Markets WHERE MarketId=@Id AND IsActive=1",
            command => command.Parameters.Add("@Id", SqlDbType.Int).Value = draft.MarketId,
            cancellationToken: cancellationToken);
        if (marketActive != 1) return BadRequest(new ApiError("market_inactive", "Select an active market."));

        var requestHash = RequestIdempotencyService.ComputeRequestHash(draft);
        var existingRequest = await requestIdempotency.FindAsync(
            userId, RequestIdempotencyService.PaymentOrderOperation, idempotencyKey!,
            null, null, false, cancellationToken);
        var replay = ReplayPaymentOrder(existingRequest, requestHash);
        if (replay is not null) return replay;

        ReceiptPrice price;
        string? baseAmountOverrideReason = null;
        if (typeKey is "ota" or "gale" or "khulijaga")
        {
            var pricing = await market2ReceiptPricing.GetPriceAsync(
                draft.MarketId, type.Name, draft.PtnNumber, draft.PropertyNumber,
                draft.BaseAmount, cancellationToken);
            if (pricing.Failure != Market2ReceiptPricingFailure.None)
                return Market2PricingError(pricing.Failure, type.Name);
            price = pricing.Price!;
        }
        else if (typeKey == "hawker")
        {
            price = ReceiptPricing.CalculateHawker();
        }
        else if (isPheri)
        {
            var mayOverrideFixedAmount = await access.HasPermissionAsync(User, "Rate.Manage", cancellationToken);
            var pheriPrice = ReceiptPricing.CalculatePheri(type.Base, type.Cgst, type.Sgst,
                draft.BaseAmount, mayOverrideFixedAmount);
            if (pheriPrice.Failure == PheriPricingFailure.BaseAmountNotConfigured)
                return UnprocessableEntity(new ApiError("pheri_rate_not_configured",
                    "Pheri Parvana base amount is not configured."));
            if (pheriPrice.Failure == PheriPricingFailure.TaxesNotConfigured)
                return UnprocessableEntity(new ApiError("pheri_rate_not_configured",
                    "Pheri Parvana tax amounts are not configured."));
            if (pheriPrice.Failure == PheriPricingFailure.BaseAmountFixed)
                return UnprocessableEntity(new ApiError("pheri_base_amount_fixed",
                    "The Pheri Parvana base amount is fixed for this account."));
            if (pheriPrice.Price is null)
                return UnprocessableEntity(new ApiError("pheri_rate_not_configured",
                    "Pheri Parvana pricing could not be calculated."));
            price = pheriPrice.Price;
            baseAmountOverrideReason = pheriPrice.BaseAmountOverrideReason;
        }
        else
        {
            return UnprocessableEntity(new ApiError("rate_not_configured", "Pheri Parvana fixed amounts are not configured."));
        }

        var previous = await receiptFinancialSummary.GetForDraftAsync(
            draft.MarketId,
            draft.PropertyNumber, draft.PtnNumber, cancellationToken);
        var totalPayable = price.TotalAmount + previous.PreviousOutstandingBalance;
        var amountReceived = draft.AmountReceived ?? totalPayable;
        if (!ReceiptPricing.IsValidAmountReceived(amountReceived, totalPayable))
            return UnprocessableEntity(new ApiError("amount_received_invalid",
                "Amount received must be greater than zero and no more than the total payable amount."));
        var amountPaise = decimal.ToInt32(decimal.Round(amountReceived * 100m, 0, MidpointRounding.AwayFromZero));
        if (amountPaise <= 0) return UnprocessableEntity(new ApiError("invalid_amount", "The calculated amount is invalid."));

        await using (var claimConnection = await db.OpenAsync(cancellationToken))
        await using (var claimTransaction = (SqlTransaction)await claimConnection.BeginTransactionAsync(
                         IsolationLevel.Serializable, cancellationToken))
        {
            existingRequest = await requestIdempotency.FindAsync(
                userId, RequestIdempotencyService.PaymentOrderOperation, idempotencyKey!,
                claimConnection, claimTransaction, true, cancellationToken);
            replay = ReplayPaymentOrder(existingRequest, requestHash);
            if (replay is not null)
            {
                await claimTransaction.RollbackAsync(cancellationToken);
                return replay;
            }

            await requestIdempotency.InsertAsync(
                userId, RequestIdempotencyService.PaymentOrderOperation, idempotencyKey!,
                requestHash, claimConnection, claimTransaction, cancellationToken);
            await claimTransaction.CommitAsync(cancellationToken);
        }

        var orderReceiptRef = "M" + Guid.NewGuid().ToString("N")[..18];
        using var providerRequest = new HttpRequestMessage(HttpMethod.Post, "https://api.razorpay.com/v1/orders");
        providerRequest.Headers.Authorization = BasicAuth(keyId, keySecret);
        providerRequest.Content = JsonContent.Create(new
        {
            amount = amountPaise,
            currency = "INR",
            receipt = orderReceiptRef,
            payment_capture = 1
        });
        using var providerResponse = await clients.CreateClient(nameof(PaymentsController))
            .SendAsync(providerRequest, cancellationToken);
        if (!providerResponse.IsSuccessStatusCode)
            return StatusCode(StatusCodes.Status502BadGateway,
                new ApiError("payment_provider_error", "Razorpay rejected the order request."));
        using var orderJson = JsonDocument.Parse(await providerResponse.Content.ReadAsStringAsync(cancellationToken));
        if (!orderJson.RootElement.TryGetProperty("id", out var orderIdNode) ||
            string.IsNullOrWhiteSpace(orderIdNode.GetString()))
            return StatusCode(StatusCodes.Status502BadGateway,
                new ApiError("payment_provider_error", "Razorpay returned an invalid order response."));
        var orderId = orderIdNode.GetString()!;
        var draftJson = JsonSerializer.Serialize(new PendingPaymentDraft(draft, type.Name,
            type.AccountHead, isPheri, price, baseAmountOverrideReason, totalPayable,
            idempotencyKey));
        var paymentOrder = new PaymentOrderDto(orderId, amountPaise, "INR", keyId);
        await using var persistenceConnection = await db.OpenAsync(cancellationToken);
        await using var persistenceTransaction = (SqlTransaction)await persistenceConnection
            .BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        try
        {
            await db.ExecuteAsync(
                @"INSERT INTO dbo.Payment
                      (RecordType,Amount,Status,PaymentMode,Gateway,GatewayOrderId,CreatedBy,
                       ReceiptDataJson,TransactionReference,InitiatedAt,FinancialYear)
                  VALUES('PendingReceiptPayment',@Amount,'Pending','Razorpay','RAZORPAY',@OrderId,
                         @UserId,@Data,@IdempotencyKey,SYSUTCDATETIME(),@FY)",
                command =>
                {
                    command.Parameters.Add("@Amount", SqlDbType.Decimal).Value = amountReceived;
                    command.Parameters.Add("@OrderId", SqlDbType.VarChar, 100).Value = orderId;
                    command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                    command.Parameters.Add("@Data", SqlDbType.NVarChar, -1).Value = draftJson;
                    command.Parameters.Add("@IdempotencyKey", SqlDbType.NVarChar, 240).Value = idempotencyKey!;
                    command.Parameters.Add("@FY", SqlDbType.VarChar, 7).Value =
                        ReceiptPricing.FinancialYear(DateTime.Now).Label;
                }, persistenceConnection, persistenceTransaction, cancellationToken);
            await requestIdempotency.CompleteAsync(
                userId, RequestIdempotencyService.PaymentOrderOperation, idempotencyKey!,
                requestHash, RequestIdempotencyService.SerializeResponse(paymentOrder),
                persistenceConnection, persistenceTransaction, cancellationToken);
            await persistenceTransaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await persistenceTransaction.RollbackAsync(cancellationToken);
            throw;
        }
        return Created("", paymentOrder);
    }

    private IActionResult Market2PricingError(
        Market2ReceiptPricingFailure failure,
        string typeName)
    {
        var message = failure switch
        {
            Market2ReceiptPricingFailure.SourceRecordNotFound =>
                $"No {typeName} record in the latest committed Market-2 import matches the entered PTN/source number and selected market.",
            Market2ReceiptPricingFailure.SourceRecordAmbiguous =>
                $"More than one {typeName} record matches these identifiers. Enter both the PTN and source number to select the correct Excel record.",
            Market2ReceiptPricingFailure.BaseAmountNotConfigured =>
                $"The matched {typeName} Excel record has no valid Chalu_Rent (current rent). Correct that Market-2 record before creating this receipt.",
            Market2ReceiptPricingFailure.TaxesNotConfigured =>
                $"{typeName} tax values and the required market-specific GST configuration are missing.",
            Market2ReceiptPricingFailure.FeeNotConfigured =>
                $"{typeName} Parvana fee is not configured.",
            _ => throw new ArgumentOutOfRangeException(nameof(failure), failure, null)
        };
        var code = failure switch
        {
            Market2ReceiptPricingFailure.SourceRecordNotFound => "market2_record_not_found",
            Market2ReceiptPricingFailure.SourceRecordAmbiguous => "market2_record_ambiguous",
            Market2ReceiptPricingFailure.BaseAmountNotConfigured => "rate_not_configured",
            Market2ReceiptPricingFailure.TaxesNotConfigured => "tax_configuration_missing",
            Market2ReceiptPricingFailure.FeeNotConfigured => "fee_not_configured",
            _ => throw new ArgumentOutOfRangeException(nameof(failure), failure, null)
        };
        return UnprocessableEntity(new ApiError(code, message));
    }

    [HttpPost("recover-captured")]
    [ProducesResponseType(typeof(ReceiptCreatedDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> RecoverCapturedPayment(CancellationToken cancellationToken)
    {
        if (!await access.CanCreateReceiptAsync(User, cancellationToken))
            return Forbid();
        var keyId = configuration["Razorpay:KeyId"];
        var keySecret = configuration["Razorpay:KeySecret"];
        if (string.IsNullOrWhiteSpace(keyId) || string.IsNullOrWhiteSpace(keySecret))
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new ApiError("payment_unavailable", "Razorpay credentials are not configured."));

        var userId = AccessService.UserId(User);
        var pendingOrders = await db.QueryAsync<(string OrderId, string Data)>(
            @"SELECT TOP (11) GatewayOrderId,ReceiptDataJson
              FROM dbo.Payment
              WHERE RecordType='PendingReceiptPayment' AND Status='Pending'
                AND GatewayOrderId IS NOT NULL AND CreatedBy=@UserId
              ORDER BY InitiatedAt DESC",
            reader => (reader.GetString(0), reader.IsDBNull(1) ? "" : reader.GetString(1)),
            command => command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId,
            cancellationToken: cancellationToken);
        if (pendingOrders.Count == 0)
            return NotFound(new ApiError("pending_payment_not_found",
                "No pending online payment was found for this account."));
        if (pendingOrders.Count > 10)
            return Conflict(new ApiError("too_many_pending_payments",
                "There are too many pending online payments to check automatically. Contact an administrator."));

        var captured = new List<(string OrderId, string PaymentId, string PaymentJson, PendingPaymentDraft Draft)>();
        foreach (var pending in pendingOrders)
        {
            PendingPaymentDraft? draft;
            try { draft = JsonSerializer.Deserialize<PendingPaymentDraft>(pending.Data); }
            catch (JsonException)
            {
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new ApiError("order_data_invalid", "Pending receipt data is invalid."));
            }
            if (draft is null)
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new ApiError("order_data_invalid", "Pending receipt data is invalid."));
            if (!await access.CanAccessMarketAsync(User, draft.Receipt.MarketId, cancellationToken) ||
                !await access.CanViewTypeAsync(User, draft.TypeName, cancellationToken))
                continue;

            using var providerRequest = new HttpRequestMessage(HttpMethod.Get,
                "https://api.razorpay.com/v1/orders/" + Uri.EscapeDataString(pending.OrderId) + "/payments");
            providerRequest.Headers.Authorization = BasicAuth(keyId, keySecret);
            using var providerResponse = await clients.CreateClient(nameof(PaymentsController))
                .SendAsync(providerRequest, cancellationToken);
            if (!providerResponse.IsSuccessStatusCode)
                return StatusCode(StatusCodes.Status502BadGateway,
                    new ApiError("payment_provider_error", "Razorpay payment verification is unavailable."));

            var providerJsonText = await providerResponse.Content.ReadAsStringAsync(cancellationToken);
            IReadOnlyList<CapturedRazorpayPayment> matches;
            try
            {
                matches = RazorpayPaymentMatcher.FindCapturedPayments(
                    providerJsonText, pending.OrderId, ExpectedAmountPaise(draft));
            }
            catch (JsonException)
            {
                return StatusCode(StatusCodes.Status502BadGateway,
                    new ApiError("payment_provider_response_invalid", "Razorpay returned an invalid payment response."));
            }
            if (matches.Count > 1)
                return Conflict(new ApiError("multiple_captured_payments",
                    "More than one captured payment matches this order. Contact an administrator."));
            if (matches.Count == 1)
                captured.Add((pending.OrderId, matches[0].PaymentId, matches[0].Json, draft));
        }

        if (captured.Count == 0)
            return Conflict(new ApiError("captured_payment_not_found",
                "No captured payment matching a pending order was found."));
        if (captured.Count > 1)
            return Conflict(new ApiError("multiple_captured_payments",
                "More than one pending order has a captured payment. Contact an administrator."));

        var match = captured[0];
        return await FinalizePaymentAsync(match.OrderId, match.PaymentId, match.PaymentJson,
            match.Draft, userId, cancellationToken);
    }

    [HttpPost("verify")]
    [ProducesResponseType(typeof(ReceiptCreatedDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Verify(VerifyPaymentRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.OrderId) || string.IsNullOrWhiteSpace(request.PaymentId) ||
            string.IsNullOrWhiteSpace(request.Signature))
            return BadRequest(new ApiError("payment_details_required", "Order, payment, and signature are required."));
        var keyId = configuration["Razorpay:KeyId"];
        var keySecret = configuration["Razorpay:KeySecret"];
        if (string.IsNullOrWhiteSpace(keyId) || string.IsNullOrWhiteSpace(keySecret))
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new ApiError("payment_unavailable", "Razorpay credentials are not configured."));

        var userId = AccessService.UserId(User);
        var rows = await db.QueryAsync<(string Data, string Status, string? TransactionReference)>(
            @"SELECT ReceiptDataJson,Status,TransactionReference FROM dbo.Payment
              WHERE RecordType='PendingReceiptPayment' AND GatewayOrderId=@OrderId AND CreatedBy=@UserId",
            reader => (reader.IsDBNull(0) ? "" : reader.GetString(0), reader.GetString(1),
                reader.IsDBNull(2) ? null : reader.GetString(2)),
            command =>
            {
                command.Parameters.Add("@OrderId", SqlDbType.VarChar, 100).Value = request.OrderId;
                command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
            }, cancellationToken: cancellationToken);
        if (rows.Count == 0) return NotFound(new ApiError("order_not_found", "Pending order was not found."));
        var pending = rows[0];
        if (!await access.CanCreateReceiptAsync(User, cancellationToken))
            return Forbid();
        if (!VerifySignature(keySecret, request.OrderId, request.PaymentId, request.Signature))
            return Unauthorized(new ApiError("payment_signature_invalid", "Razorpay signature verification failed."));
        if (pending.Status == "Completed" &&
            !string.IsNullOrWhiteSpace(pending.TransactionReference))
            return await CompletedOrderResultAsync(
                pending.TransactionReference!, userId, request.PaymentId, cancellationToken);
        if (pending.Status != "Pending")
            return Conflict(new ApiError("order_already_processed", "This order cannot be processed again."));

        PendingPaymentDraft? draft;
        try { draft = JsonSerializer.Deserialize<PendingPaymentDraft>(pending.Data); }
        catch (JsonException) { return StatusCode(500, new ApiError("order_data_invalid", "Pending receipt data is invalid.")); }
        if (draft is null) return StatusCode(500, new ApiError("order_data_invalid", "Pending receipt data is invalid."));
        if (!await access.CanAccessMarketAsync(User, draft.Receipt.MarketId, cancellationToken) ||
            !await access.CanViewTypeAsync(User, draft.TypeName, cancellationToken))
            return Forbid();

        using var providerRequest = new HttpRequestMessage(HttpMethod.Get,
            "https://api.razorpay.com/v1/payments/" + Uri.EscapeDataString(request.PaymentId));
        providerRequest.Headers.Authorization = BasicAuth(keyId, keySecret);
        using var providerResponse = await clients.CreateClient(nameof(PaymentsController))
            .SendAsync(providerRequest, cancellationToken);
        if (!providerResponse.IsSuccessStatusCode)
            return StatusCode(StatusCodes.Status502BadGateway,
                new ApiError("payment_provider_error", "Razorpay payment verification is unavailable."));
        var providerJsonText = await providerResponse.Content.ReadAsStringAsync(cancellationToken);
        using var paymentJson = JsonDocument.Parse(providerJsonText);
        var payment = paymentJson.RootElement;
        if (!RazorpayPaymentMatcher.IsMatchingCapturedPayment(
            payment, request.OrderId, ExpectedAmountPaise(draft)))
            return Conflict(new ApiError("payment_not_captured", "Payment does not match the order or is not captured."));

        return await FinalizePaymentAsync(request.OrderId, request.PaymentId, providerJsonText,
            draft, userId, cancellationToken);
    }

    private async Task<IActionResult> FinalizePaymentAsync(
        string orderId,
        string paymentId,
        string providerJsonText,
        PendingPaymentDraft draft,
        int userId,
        CancellationToken cancellationToken)
    {
        await using var connection = await db.OpenAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        var transactionCompleted = false;
        try
        {
            var claimed = await db.ExecuteAsync(
                @"UPDATE dbo.Payment SET Status='Processing'
                  WHERE RecordType='PendingReceiptPayment' AND GatewayOrderId=@OrderId
                    AND CreatedBy=@UserId AND Status='Pending'",
                command =>
                {
                    command.Parameters.Add("@OrderId", SqlDbType.VarChar, 100).Value = orderId;
                    command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                }, connection, transaction, cancellationToken);
            if (claimed == 0)
            {
                var latest = await db.QueryAsync<(string Status, string? TransactionReference)>(
                    @"SELECT Status,TransactionReference FROM dbo.Payment WITH (UPDLOCK,HOLDLOCK)
                      WHERE RecordType='PendingReceiptPayment' AND GatewayOrderId=@OrderId
                        AND CreatedBy=@UserId",
                    reader => (reader.GetString(0), reader.IsDBNull(1) ? null : reader.GetString(1)),
                    command =>
                    {
                        command.Parameters.Add("@OrderId", SqlDbType.VarChar, 100).Value = orderId;
                        command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                    }, connection, transaction, cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                transactionCompleted = true;
                if (latest.Count == 1 && latest[0].Status == "Completed" &&
                    !string.IsNullOrWhiteSpace(latest[0].TransactionReference))
                    return await CompletedOrderResultAsync(
                        latest[0].TransactionReference!, userId, paymentId, cancellationToken);
                return Conflict(new ApiError("order_already_processed", "This order cannot be processed again."));
            }

            var creator = new ApiController(
                db, access, market2ReceiptPricing, customerPtnLookup, receiptFieldConfiguration,
                requestIdempotency, receiptFinancialSummary,
                configuration, clients)
            {
                ControllerContext = new ControllerContext { HttpContext = HttpContext }
            };
            var receipt = await creator.CreatePaidReceiptAsync(draft.Receipt, userId, draft.TypeName,
                draft.AccountHeadId, draft.Price, draft.IsPheri, "Razorpay", paymentId,
                providerJsonText, cancellationToken, connection, transaction,
                draft.BaseAmountOverrideReason, orderId, draft.IdempotencyKey);
            var finalized = await db.ExecuteAsync(
                @"UPDATE dbo.Payment SET Status='Completed',ReceiptDataJson=N'{}',
                    TransactionReference=@ReceiptNumber,CompletedAt=SYSUTCDATETIME()
                  WHERE RecordType='PendingReceiptPayment' AND GatewayOrderId=@OrderId
                    AND CreatedBy=@UserId AND Status='Processing'",
                command =>
                {
                    command.Parameters.Add("@ReceiptNumber", SqlDbType.NVarChar, 240).Value = receipt.ReceiptNumber;
                    command.Parameters.Add("@OrderId", SqlDbType.VarChar, 100).Value = orderId;
                    command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                }, connection, transaction, cancellationToken);
            if (finalized != 1)
                throw new InvalidOperationException("The payment order could not be finalized.");
            await transaction.CommitAsync(cancellationToken);
            transactionCompleted = true;
            return Ok(receipt);
        }
        catch
        {
            if (!transactionCompleted)
                await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    private static int ExpectedAmountPaise(PendingPaymentDraft draft)
    {
        var expectedAmount = draft.Receipt.AmountReceived ??
            draft.TotalPayableAmount ?? draft.Price.TotalAmount;
        return decimal.ToInt32(
            decimal.Round(expectedAmount * 100m, 0, MidpointRounding.AwayFromZero));
    }

    private IActionResult? ReplayPaymentOrder(IdempotencyRecord? existing, byte[] requestHash)
    {
        if (existing is null) return null;
        if (!RequestIdempotencyService.MatchesRequestHash(existing, requestHash))
            return Conflict(new ApiError("idempotency_key_reused",
                "This Idempotency-Key was already used with a different payment request."));
        if (existing.Status != "Completed" || existing.ResponseJson is null)
            return Conflict(new ApiError("idempotency_request_in_progress",
                "The earlier payment order request is still processing."));

        var paymentOrder = RequestIdempotencyService.DeserializeResponse<PaymentOrderDto>(
            existing.ResponseJson);
        return Created("", paymentOrder);
    }

    private static AuthenticationHeaderValue BasicAuth(string keyId, string secret) =>
        new("Basic", Convert.ToBase64String(Encoding.ASCII.GetBytes(keyId + ":" + secret)));

    private static bool VerifySignature(string secret, string orderId, string paymentId, string supplied)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var expected = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(orderId + "|" + paymentId))).ToLowerInvariant();
        var actual = supplied.ToLowerInvariant();
        return expected.Length == actual.Length &&
            CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(expected), Encoding.ASCII.GetBytes(actual));
    }

    private async Task<ReceiptCreatedDto?> ReceiptResultAsync(long receiptId, CancellationToken cancellationToken)
    {
        var rows = await db.QueryAsync<ReceiptCreatedDto>(
            @"SELECT ReceiptId,ReceiptNumber,FinancialYear,BaseAmount,CGSTAmount,SGSTAmount,
                     ParvanaFeeAmount,TotalAmount,Status,PaymentMode,
                     COALESCE(AmountReceived,TotalPayableAmount,TotalAmount),
                     COALESCE(RemainingPendingAmount,0)
              FROM dbo.New_Receipts WHERE ReceiptId=@Id AND IsDeleted=0",
            reader => new ReceiptCreatedDto(reader.GetInt64(0), reader.GetString(1), reader.GetString(2),
                reader.GetDecimal(3), reader.GetDecimal(4), reader.GetDecimal(5), reader.GetDecimal(6),
                reader.GetDecimal(7), reader.GetString(8), reader.GetString(9))
            {
                AmountReceived = reader.GetDecimal(10),
                RemainingPendingAmount = reader.GetDecimal(11)
            },
            command => command.Parameters.Add("@Id", SqlDbType.BigInt).Value = receiptId,
            cancellationToken: cancellationToken);
        return rows.SingleOrDefault();
    }

    private async Task<IActionResult> CompletedOrderResultAsync(
        string receiptNumber,
        int userId,
        string paymentId,
        CancellationToken cancellationToken)
    {
        var receiptRows = await db.QueryAsync<(long Id, int MarketId, string TypeName)>(
            @"SELECT r.ReceiptId,r.MarketId,rt.TypeName
              FROM dbo.New_Receipts r
              INNER JOIN dbo.ReceiptTypes rt ON rt.ReceiptTypeId=r.ReceiptTypeId
              WHERE r.ReceiptNumber=@ReceiptNumber AND r.EmployeeUserId=@UserId
                AND r.IsDeleted=0",
            reader => (reader.GetInt64(0), reader.GetInt32(1), reader.GetString(2)),
            command =>
            {
                command.Parameters.Add("@ReceiptNumber", SqlDbType.VarChar, 30).Value = receiptNumber;
                command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
            }, cancellationToken: cancellationToken);
        if (receiptRows.Count != 1)
            return StatusCode(500, new ApiError("receipt_missing", "The completed receipt was not found."));
        var receipt = receiptRows[0];
        if (!await access.CanAccessMarketAsync(User, receipt.MarketId, cancellationToken) ||
            !await access.CanViewTypeAsync(User, receipt.TypeName, cancellationToken))
            return Forbid();
        if (!await IsPaymentForReceiptAsync(receipt.Id, paymentId, cancellationToken))
            return Unauthorized(new ApiError("payment_mismatch", "Payment does not match the finalized order."));
        var completed = await ReceiptResultAsync(receipt.Id, cancellationToken);
        return completed is null
            ? StatusCode(500, new ApiError("receipt_missing", "The completed receipt was not found."))
            : Ok(completed);
    }

    private async Task<bool> IsPaymentForReceiptAsync(long receiptId, string paymentId,
        CancellationToken cancellationToken) =>
        await db.ScalarAsync<int>(
            @"SELECT COUNT(*) FROM dbo.Payment p
              INNER JOIN dbo.New_Receipts r ON r.ReceiptNumber=p.TransactionReference
              WHERE r.ReceiptId=@ReceiptId AND p.RecordType='PaymentTransaction'
                AND p.Gateway='RAZORPAY' AND p.GatewayPaymentId=@PaymentId AND p.Status='Success'",
            command =>
            {
                command.Parameters.Add("@ReceiptId", SqlDbType.BigInt).Value = receiptId;
                command.Parameters.Add("@PaymentId", SqlDbType.VarChar, 100).Value = paymentId;
            }, cancellationToken: cancellationToken) == 1;

    private sealed record PendingPaymentDraft(CreateReceiptRequest Receipt, string TypeName,
        int? AccountHeadId, bool IsPheri, ReceiptPrice Price, string? BaseAmountOverrideReason,
        decimal? TotalPayableAmount = null, string? IdempotencyKey = null);
}
