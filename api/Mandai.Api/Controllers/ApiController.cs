using System.Data;
using System.Globalization;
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
[Route("api/v1")]
public sealed class ApiController(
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
    [HttpGet("users/me")]
    [ProducesResponseType(typeof(AuthenticatedUserDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
    {
        var userId = AccessService.UserId(User);
        var rows = await db.QueryAsync<(int Id, int Serial, string Name, string Mobile, string Role)>(
            @"SELECT u.UserId,u.EmployeeSerialNo,u.FullName,u.MobileNumber,r.RoleName
              FROM dbo.Users u INNER JOIN dbo.Roles r ON r.RoleId=u.RoleId
              WHERE u.UserId=@UserId AND u.IsActive=1 AND r.IsActive=1",
            reader => (reader.GetInt32(0), reader.GetInt32(1), reader.GetString(2),
                reader.GetString(3), reader.GetString(4)),
            command => command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId,
            cancellationToken: cancellationToken);
        if (rows.Count == 0) return Unauthorized();
        return Ok(await UserDtoAsync(rows[0], cancellationToken));
    }

    [HttpGet("permissions")]
    public async Task<IActionResult> Permissions(CancellationToken cancellationToken)
    {
        var role = AccessService.Role(User);
        var permissions = await db.QueryAsync<PermissionDto>(
            @"SELECT p.PermissionCode,p.PermissionName FROM dbo.RolePermissions rp
              INNER JOIN dbo.Permissions p ON p.PermissionId=rp.PermissionId
              INNER JOIN dbo.Roles r ON r.RoleId=rp.RoleId
              WHERE r.RoleName=@Role AND r.IsActive=1 AND p.IsActive=1
              ORDER BY p.PermissionCode",
            reader => new PermissionDto(reader.GetString(0), reader.GetString(1)),
            command => command.Parameters.Add("@Role", SqlDbType.NVarChar, 50).Value = role,
            cancellationToken: cancellationToken);
        return Ok(permissions);
    }

    [HttpGet("markets")]
    public async Task<IActionResult> Markets(CancellationToken cancellationToken)
    {
        var canManageMarkets = await access.HasPermissionAsync(User, "Market.Manage", cancellationToken);
        if (!canManageMarkets &&
            !await access.HasPermissionAsync(User, "Market.View", cancellationToken))
        {
            return Forbid();
        }
        var sql = @"SELECT m.MarketId,m.MarketCode,m.MarketName,m.MarketNameMr,m.Address,m.Ward,m.IsActive
                    FROM dbo.Markets m WHERE m.IsActive=1";
        var requiresAssignment = !canManageMarkets;
        if (requiresAssignment)
        {
            sql += @" AND EXISTS (SELECT 1 FROM dbo.EmployeeMarketAssignment ema
                      WHERE ema.MarketId=m.MarketId AND ema.UserId=@UserId AND ema.IsActive=1
                        AND ema.AssignedFrom<=CAST(SYSUTCDATETIME() AS DATE)
                        AND (ema.AssignedTo IS NULL OR ema.AssignedTo>=CAST(SYSUTCDATETIME() AS DATE)))";
        }
        sql += " ORDER BY m.MarketName";
        var rows = await db.QueryAsync<MarketDto>(sql, reader => new MarketDto(
            reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
            NullableString(reader, 3), NullableString(reader, 4), NullableString(reader, 5), reader.GetBoolean(6)),
            command =>
            {
            if (requiresAssignment)
                    command.Parameters.Add("@UserId", SqlDbType.Int).Value = AccessService.UserId(User);
            }, cancellationToken: cancellationToken);
        return Ok(rows);
    }

    [HttpGet("receipt-types")]
    public async Task<IActionResult> ReceiptTypes(CancellationToken cancellationToken)
    {
        if (!await access.CanCreateReceiptAsync(User, cancellationToken))
            return Forbid();
        var mayViewPheri = await access.CanViewTypeAsync(User, "Receipt", cancellationToken);
        var rows = await db.QueryAsync<ReceiptTypeDto>(
            @"SELECT ReceiptTypeId,TypeName,FixedBaseAmount,FixedCGSTAmount,FixedSGSTAmount
              FROM dbo.ReceiptTypes
              WHERE IsActive=1 AND (
                LOWER(LTRIM(RTRIM(TypeName))) IN ('ota','gale','khulijaga','hawker')
                OR (@CanPheri=1 AND LOWER(LTRIM(RTRIM(TypeName))) IN ('receipt','pheri parvana','feri parvana')))
              ORDER BY CASE
                  WHEN LOWER(LTRIM(RTRIM(TypeName))) IN ('ota','gale','khulijaga','hawker') THEN 0
                  ELSE 1 END,TypeName",
            reader => new ReceiptTypeDto(reader.GetInt32(0), reader.GetString(1),
                reader.IsDBNull(2) ? null : reader.GetDecimal(2),
                reader.IsDBNull(3) ? null : reader.GetDecimal(3),
                reader.IsDBNull(4) ? null : reader.GetDecimal(4)),
            command => command.Parameters.Add("@CanPheri", SqlDbType.Bit).Value = mayViewPheri,
            cancellationToken: cancellationToken);
        return Ok(rows);
    }

    [HttpGet("receipt-field-configuration")]
    public async Task<IActionResult> ReceiptFieldConfiguration(CancellationToken cancellationToken)
    {
        if (!await access.CanCreateReceiptAsync(User, cancellationToken))
            return Forbid();
        return Ok(await receiptFieldConfiguration.GetAsync(cancellationToken));
    }

    [HttpGet("peths")]
    public async Task<IActionResult> Peths(CancellationToken cancellationToken)
    {
        var rows = await db.QueryAsync<PethDto>(
            @"SELECT PethId,ExternalPethId,PethNameMr,PethNameEn
              FROM dbo.PethMaster WHERE IsActive=1 ORDER BY ExternalPethId",
            reader => new PethDto(reader.GetInt32(0), reader.GetInt32(1),
                reader.GetString(2), reader.GetString(3)),
            cancellationToken: cancellationToken);
        return Ok(rows);
    }

    [HttpGet("zones")]
    public async Task<IActionResult> Zones(CancellationToken cancellationToken)
    {
        var rows = await db.QueryAsync<ZoneDto>(
            @"SELECT ZoneId,ZoneName,ZoneNameMr
              FROM dbo.ZoneMaster WHERE IsActive=1 ORDER BY ZoneName",
            reader => new ZoneDto(reader.GetInt32(0), reader.GetString(1), NullableString(reader, 2)),
            cancellationToken: cancellationToken);
        return Ok(rows);
    }

    [HttpGet("customers/lookup")]
    public async Task<IActionResult> CustomerLookup(
        [FromQuery] string ptnNumber,
        [FromQuery] int? marketId,
        CancellationToken cancellationToken)
    {
        var ptn = CustomerPtnNumber.NormalizeForLookup(ptnNumber);
        if (ptn.Length is < 1 or > 30 || marketId is < 1)
            return BadRequest(new ApiError("invalid_customer_lookup", "Enter a valid PTN Number and optional market."));
        if (marketId.HasValue &&
            !await access.CanAccessMarketAsync(User, marketId.Value, cancellationToken))
            return Forbid();
        var rows = await customerPtnLookup.FindAsync(ptn, marketId, cancellationToken);
        foreach (var mappedMarket in rows.Where(row => row.MarketId.HasValue)
                     .Select(row => row.MarketId!.Value).Distinct())
        {
            if (!await access.CanAccessMarketAsync(User, mappedMarket, cancellationToken))
                return Forbid();
        }
        return rows.Count == 0
            ? NotFound(new ApiError("customer_not_found", "No active customer mapping was found for this PTN Number."))
            : Ok(rows);
    }

    [HttpGet("properties/details")]
    public async Task<IActionResult> PropertyDetails(
        [FromQuery] int? propertyId,
        [FromQuery] int? marketId,
        [FromQuery] string? sourceNumber,
        CancellationToken cancellationToken)
    {
        if (propertyId is < 1 &&
            (marketId is < 1 || string.IsNullOrWhiteSpace(sourceNumber)))
            return BadRequest(new ApiError("invalid_property_details",
                "Enter a property ID or market and source number."));
        if (marketId.HasValue &&
            !await access.CanAccessMarketAsync(User, marketId.Value, cancellationToken))
            return Forbid();
        var canViewSensitive = await access.HasPermissionAsync(
            User, "Property.Sensitive.View", cancellationToken);
        var rows = await db.QueryAsync<PropertyDetailsDto>(
            @"SELECT p.PropertyId,p.MarketId,p.OtaGaleNo,p.GaleLocation,p.GaleOwner,
                     p.OwnerAddress,p.OwnerMobileNumber,p.OwnerPermanentLocation,p.GSTRegistered,p.GSTIN,
                     CASE WHEN @CanViewSensitive=1 THEN p.BankAccountNumber ELSE NULL END,
                     CASE WHEN @CanViewSensitive=1 THEN p.AccountHolderName ELSE NULL END,
                     CASE WHEN @CanViewSensitive=1 THEN p.IFSCCode ELSE NULL END,
                     CASE WHEN @CanViewSensitive=1 THEN p.Branch ELSE NULL END,
                     p.RentType,p.RentAmount
              FROM dbo.PropertyDetails p
              WHERE (@PropertyId IS NOT NULL AND p.PropertyId=@PropertyId)
                 OR (@PropertyId IS NULL AND p.MarketId=@MarketId
                     AND p.OtaGaleNo=@SourceNumber)",
            reader => new PropertyDetailsDto(
                reader.GetInt32(0), reader.GetInt32(1), reader.GetString(2),
                NullableString(reader, 3), NullableString(reader, 4),
                NullableString(reader, 5), NullableString(reader, 6),
                NullableString(reader, 7),
                reader.IsDBNull(8) ? null : reader.GetBoolean(8),
                NullableString(reader, 9), NullableString(reader, 10),
                NullableString(reader, 11), NullableString(reader, 12),
                NullableString(reader, 13), NullableString(reader, 14),
                reader.IsDBNull(15) ? null : reader.GetDecimal(15)),
            command =>
            {
                command.Parameters.Add("@PropertyId", SqlDbType.Int).Value =
                    (object?)propertyId ?? DBNull.Value;
                command.Parameters.Add("@MarketId", SqlDbType.Int).Value =
                    (object?)marketId ?? DBNull.Value;
                command.Parameters.Add("@SourceNumber", SqlDbType.VarChar, 30).Value =
                    string.IsNullOrWhiteSpace(sourceNumber)
                        ? DBNull.Value : sourceNumber.Trim();
                command.Parameters.Add("@CanViewSensitive", SqlDbType.Bit).Value =
                    canViewSensitive;
            }, cancellationToken: cancellationToken);
        if (rows.Count == 0)
            return NotFound(new ApiError("property_details_not_found",
                "No property details were found for this source number."));
        if (rows[0].MarketId > 0 &&
            !await access.CanAccessMarketAsync(User, rows[0].MarketId, cancellationToken))
            return Forbid();
        return Ok(rows[0]);
    }

    [HttpPost("receipts/quote")]
    [ProducesResponseType(typeof(ReceiptQuoteDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> QuoteReceipt(CreateReceiptRequest request, CancellationToken cancellationToken)
    {
        if (!await access.CanCreateReceiptAsync(User, cancellationToken))
            return Forbid();
        if (!ReceiptPricing.IsValidBaseAmount(request.BaseAmount))
            return BadRequest(new ApiError("invalid_base_amount",
                "Enter a positive amount with no more than two decimal places."));
        if (!await access.CanAccessMarketAsync(User, request.MarketId, cancellationToken))
            return Forbid();
        var masterSelectionError = await ValidatePethAndZoneAsync(request.PethId, request.ZoneId, cancellationToken);
        if (masterSelectionError is not null) return BadRequest(masterSelectionError);
        var previousSummary = await receiptFinancialSummary.GetForDraftAsync(
            request.MarketId,
            request.PropertyNumber, request.PtnNumber, cancellationToken);
        var uid = AccessService.UserId(User);
        var types = await db.QueryAsync<(string Name, decimal? Base, decimal? Cgst, decimal? Sgst, int? AccountHead)>(
            @"SELECT TypeName,FixedBaseAmount,FixedCGSTAmount,FixedSGSTAmount,FixedAccountHeadId
              FROM dbo.ReceiptTypes WHERE ReceiptTypeId=@Id AND IsActive=1",
            reader => (reader.GetString(0), reader.IsDBNull(1) ? null : reader.GetDecimal(1),
                reader.IsDBNull(2) ? null : reader.GetDecimal(2), reader.IsDBNull(3) ? null : reader.GetDecimal(3),
                reader.IsDBNull(4) ? null : reader.GetInt32(4)),
            command => command.Parameters.Add("@Id", SqlDbType.Int).Value = request.ReceiptTypeId,
            cancellationToken: cancellationToken);
        if (types.Count == 0 || !await access.CanViewTypeAsync(User, types[0].Name, cancellationToken))
            return Forbid();
        var type = types[0];
        var typeName = type.Name.Trim().ToLowerInvariant();
        var isPheri = AccessService.IsPheriType(typeName);
        var ptnError = await customerPtnLookup.ValidateReceiptAsync(
            request, type.Name, false, cancellationToken);
        if (ptnError is not null) return UnprocessableEntity(ptnError);
        if (isPheri && (string.IsNullOrWhiteSpace(request.ApplicantAddress) ||
            string.IsNullOrWhiteSpace(request.BusinessType) || string.IsNullOrWhiteSpace(request.Particulars) ||
            (request.Particulars.Trim().Length > 300) ||
            request.LicenseValidFrom is null || type.AccountHead is null))
            return UnprocessableEntity(new ApiError("pheri_details_required",
                "Pheri Parvana requires applicant address, business type, particulars, validity date, and configured account head."));

        var marketActive = await db.ScalarAsync<int>(
            "SELECT COUNT(*) FROM dbo.Markets WHERE MarketId=@Id AND IsActive=1",
            command => command.Parameters.Add("@Id", SqlDbType.Int).Value = request.MarketId,
            cancellationToken: cancellationToken);
        if (marketActive != 1) return BadRequest(new ApiError("market_inactive", "Select an active market."));
        ReceiptPrice price;
        if (typeName is "ota" or "gale" or "khulijaga")
        {
            var pricing = await market2ReceiptPricing.GetPriceAsync(
                request.MarketId, type.Name, request.PtnNumber, request.PropertyNumber,
                request.BaseAmount, cancellationToken);
            if (pricing.Failure != Market2ReceiptPricingFailure.None)
                return Market2PricingError(pricing.Failure, type.Name);

            price = pricing.Price!;
            return Ok(WithFinancialSummary(new ReceiptQuoteDto(request.MarketId, request.ReceiptTypeId,
                ReceiptPricing.FinancialYear(DateTime.Now).Label, price.BaseAmount, price.CgstAmount,
                price.SgstAmount, price.ParvanaFeeAmount, price.TotalAmount)
            {
                CanEnterBaseAmount = true
            }, previousSummary));
        }
        else if (typeName == "hawker")
        {
            price = ReceiptPricing.CalculateHawker();
        }
        else if (isPheri)
        {
            var mayOverrideFixedAmount = await access.HasPermissionAsync(User, "Rate.Manage", cancellationToken);
            var pheriPrice = ReceiptPricing.CalculatePheri(type.Base, type.Cgst, type.Sgst,
                request.BaseAmount, mayOverrideFixedAmount);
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
            return Ok(WithFinancialSummary(new ReceiptQuoteDto(request.MarketId, request.ReceiptTypeId,
                ReceiptPricing.FinancialYear(DateTime.Now).Label, price.BaseAmount, price.CgstAmount,
                price.SgstAmount, price.ParvanaFeeAmount, price.TotalAmount)
            {
                CanEnterBaseAmount = mayOverrideFixedAmount
            }, previousSummary));
        }
        else
        {
            return UnprocessableEntity(new ApiError("receipt_type_unsupported",
                "This receipt type is not supported for mobile receipt creation."));
        }
        return Ok(WithFinancialSummary(new ReceiptQuoteDto(request.MarketId, request.ReceiptTypeId,
            ReceiptPricing.FinancialYear(DateTime.Now).Label, price.BaseAmount, price.CgstAmount,
            price.SgstAmount, price.ParvanaFeeAmount, price.TotalAmount), previousSummary));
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

    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(DashboardDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Dashboard([FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate, CancellationToken cancellationToken)
    {
        if (fromDate.HasValue != toDate.HasValue || !ValidDateRange(fromDate, toDate))
            return BadRequest(new ApiError("invalid_date_range", "Dashboard date range is invalid."));
        var uid = AccessService.UserId(User);
        var role = AccessService.Role(User);
        var mayViewPheri = await access.IsPheriAuthorizedAsync(uid, cancellationToken);
        var scope = ReceiptScope("r", role, mayViewPheri);
        var today = DateTime.Today;
        var month = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var rangeFrom = fromDate?.ToDateTime(TimeOnly.MinValue) ?? month;
        var rangeTo = toDate?.ToDateTime(TimeOnly.MinValue).AddDays(1) ?? today.AddDays(1);
        var row = await db.QueryAsync<DashboardDto>(
            $@"SELECT
                COALESCE(SUM(CASE WHEN r.Status='Paid' AND r.IssueDate>=@Today THEN r.TotalAmount ELSE 0 END),0) AS TodayTotal,
                COALESCE(SUM(CASE WHEN r.Status='Paid' AND r.IssueDate>=@Month THEN r.TotalAmount ELSE 0 END),0) AS MonthTotal,
                COALESCE(SUM(CASE WHEN r.Status='Paid' AND r.PaymentMode='Cash' AND r.IssueDate>=@Month THEN r.TotalAmount ELSE 0 END),0) AS CashTotal,
                COALESCE(SUM(CASE WHEN r.Status='Paid' AND r.PaymentMode<>'Cash' AND r.IssueDate>=@Month THEN r.TotalAmount ELSE 0 END),0) AS OnlineTotal,
                COALESCE(SUM(CASE WHEN r.Status='Paid' AND r.IssueDate>=@Month THEN 1 ELSE 0 END),0) AS PaidReceiptCount,
                COALESCE(SUM(CASE WHEN r.Status='Pending' THEN 1 ELSE 0 END),0) AS PendingReceiptCount
              FROM dbo.New_Receipts r INNER JOIN dbo.ReceiptTypes rt ON rt.ReceiptTypeId=r.ReceiptTypeId
              WHERE r.IsDeleted=0 {scope.Sql}",
            reader => new DashboardDto(reader.GetDecimal(0), reader.GetDecimal(1), reader.GetDecimal(2),
                reader.GetDecimal(3), reader.GetInt32(4), reader.GetInt32(5), [], []),
            command =>
            {
                command.Parameters.Add("@Today", SqlDbType.DateTime2).Value = today;
                command.Parameters.Add("@Month", SqlDbType.DateTime2).Value = month;
                BindScope(command, scope, uid);
            }, cancellationToken: cancellationToken);
        var markets = await db.QueryAsync<DashboardBreakdownDto>(
            $@"SELECT m.MarketName,SUM(r.TotalAmount),COUNT(*)
               FROM dbo.New_Receipts r
               INNER JOIN dbo.ReceiptTypes rt ON rt.ReceiptTypeId=r.ReceiptTypeId
               INNER JOIN dbo.Markets m ON m.MarketId=r.MarketId
               WHERE r.IsDeleted=0 AND r.Status='Paid' AND r.IssueDate>=@From
                 AND r.IssueDate<@To {scope.Sql}
               GROUP BY m.MarketName ORDER BY m.MarketName",
            reader => new DashboardBreakdownDto(reader.GetString(0),
                reader.GetDecimal(1), reader.GetInt32(2)),
            command =>
            {
                command.Parameters.Add("@From", SqlDbType.DateTime2).Value = rangeFrom;
                command.Parameters.Add("@To", SqlDbType.DateTime2).Value = rangeTo;
                BindScope(command, scope, uid);
            }, cancellationToken: cancellationToken);
        var employees = await db.QueryAsync<DashboardBreakdownDto>(
            $@"SELECT u.FullName,SUM(r.TotalAmount),COUNT(*)
               FROM dbo.New_Receipts r
               INNER JOIN dbo.ReceiptTypes rt ON rt.ReceiptTypeId=r.ReceiptTypeId
               INNER JOIN dbo.Users u ON u.UserId=r.EmployeeUserId
               WHERE r.IsDeleted=0 AND r.Status='Paid' AND r.IssueDate>=@From
                 AND r.IssueDate<@To {scope.Sql}
               GROUP BY u.FullName ORDER BY u.FullName",
            reader => new DashboardBreakdownDto(reader.GetString(0),
                reader.GetDecimal(1), reader.GetInt32(2)),
            command =>
            {
                command.Parameters.Add("@From", SqlDbType.DateTime2).Value = rangeFrom;
                command.Parameters.Add("@To", SqlDbType.DateTime2).Value = rangeTo;
                BindScope(command, scope, uid);
            }, cancellationToken: cancellationToken);
        var totals = row.SingleOrDefault() ?? new DashboardDto(0m, 0m, 0m, 0m, 0, 0, [], []);
        return Ok(totals with { Markets = markets, Employees = employees });
    }

    [HttpGet("customers")]
    public async Task<IActionResult> Customers([FromQuery] string? search, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25, CancellationToken cancellationToken = default)
    {
        if (!ValidPage(ref page, ref pageSize, out var error)) return error!;
        var uid = AccessService.UserId(User);
        var role = AccessService.Role(User);
        var mayViewPheri = await access.IsPheriAuthorizedAsync(uid, cancellationToken);
        var scope = ReceiptScope("r", role, mayViewPheri);
        var searchFilter = string.IsNullOrWhiteSpace(search) ? "" :
            @" AND (c.FullName LIKE @Search OR c.MobileNumber LIKE @Search OR c.Email LIKE @Search
                OR p.OtaGaleNo LIKE @Search)";
        var filter = $@"EXISTS (SELECT 1 FROM dbo.New_Receipts r
            INNER JOIN dbo.ReceiptTypes rt ON rt.ReceiptTypeId=r.ReceiptTypeId
            LEFT JOIN dbo.PropertyDetails p ON p.PropertyId=r.PropertyId
            WHERE r.CustomerId=c.CustomerId AND r.IsDeleted=0 {scope.Sql}{searchFilter})";
        var total = await db.ScalarAsync<int>(
            $"SELECT COUNT(*) FROM dbo.Customers c WHERE {filter}",
            command =>
            {
                BindScope(command, scope, uid);
                if (!string.IsNullOrWhiteSpace(search))
                    command.Parameters.Add("@Search", SqlDbType.NVarChar, 200).Value = $"%{search.Trim()}%";
            }, cancellationToken: cancellationToken);
        var rows = await db.QueryAsync<CustomerDto>(
            $@"SELECT c.CustomerId,c.FullName,c.MobileNumber,c.Email FROM dbo.Customers c
                WHERE {filter} ORDER BY c.FullName
                OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY",
            reader => new CustomerDto(reader.GetInt32(0), reader.GetString(1), reader.GetString(2), NullableString(reader, 3)),
            command =>
            {
                BindScope(command, scope, uid);
                if (!string.IsNullOrWhiteSpace(search))
                    command.Parameters.Add("@Search", SqlDbType.NVarChar, 200).Value = $"%{search.Trim()}%";
                command.Parameters.Add("@Offset", SqlDbType.Int).Value = (page - 1) * pageSize;
                command.Parameters.Add("@PageSize", SqlDbType.Int).Value = pageSize;
            }, cancellationToken: cancellationToken);
        return Ok(new PagedResponse<CustomerDto>(rows, total ?? 0, page, pageSize));
    }

    [HttpGet("customers/{id:int}")]
    public async Task<IActionResult> CustomerDetails(int id, CancellationToken cancellationToken)
    {
        var userId = AccessService.UserId(User);
        var scope = ReceiptScope("r", AccessService.Role(User),
            await access.IsPheriAuthorizedAsync(userId, cancellationToken));
        var customers = await db.QueryAsync<CustomerDto>(
            $@"SELECT c.CustomerId,c.FullName,c.MobileNumber,c.Email FROM dbo.Customers c
               WHERE c.CustomerId=@Id AND EXISTS (
                 SELECT 1 FROM dbo.New_Receipts r
                 INNER JOIN dbo.ReceiptTypes rt ON rt.ReceiptTypeId=r.ReceiptTypeId
                 WHERE r.CustomerId=c.CustomerId AND r.IsDeleted=0 {scope.Sql})",
            reader => new CustomerDto(reader.GetInt32(0), reader.GetString(1),
                reader.GetString(2), NullableString(reader, 3)),
            command =>
            {
                command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                BindScope(command, scope, userId);
            }, cancellationToken: cancellationToken);
        if (customers.Count == 0) return NotFound();

        var properties = await db.QueryAsync<CustomerPropertyDto>(
            $@"SELECT DISTINCT p.OtaGaleNo,m.MarketName
               FROM dbo.PropertyDetails p
               INNER JOIN dbo.Markets m ON m.MarketId=p.MarketId
               INNER JOIN dbo.New_Receipts r ON r.PropertyId=p.PropertyId
               INNER JOIN dbo.ReceiptTypes rt ON rt.ReceiptTypeId=r.ReceiptTypeId
               WHERE r.CustomerId=@Id AND r.IsDeleted=0
                 AND p.OtaGaleNo NOT LIKE 'MOB-AUTO-%' {scope.Sql}
               ORDER BY m.MarketName,p.OtaGaleNo",
            reader => new CustomerPropertyDto(reader.GetString(0), reader.GetString(1)),
            command =>
            {
                command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                BindScope(command, scope, userId);
            }, cancellationToken: cancellationToken);
        var receiptHistory = await db.QueryAsync<CustomerReceiptDto>(
            $@"SELECT r.ReceiptId,r.ReceiptNumber,r.IssueDate,r.TotalAmount,r.Status
               FROM dbo.New_Receipts r
               INNER JOIN dbo.ReceiptTypes rt ON rt.ReceiptTypeId=r.ReceiptTypeId
               WHERE r.CustomerId=@Id AND r.IsDeleted=0 {scope.Sql}
               ORDER BY r.IssueDate DESC,r.ReceiptId DESC",
            reader => new CustomerReceiptDto(reader.GetInt64(0), reader.GetString(1),
                reader.GetDateTime(2), reader.GetDecimal(3), reader.GetString(4)),
            command =>
            {
                command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                BindScope(command, scope, userId);
            }, cancellationToken: cancellationToken);
        var customer = customers[0];
        return Ok(new CustomerDetailsDto(customer.CustomerId, customer.FullName,
            customer.MobileNumber, customer.Email, properties, receiptHistory));
    }

    [HttpGet("receipts")]
    public async Task<IActionResult> Receipts([FromQuery] string? search, [FromQuery] string? status,
        [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, [FromQuery] int? marketId,
        [FromQuery] int? receiptTypeId, [FromQuery] string? paymentMode,
        [FromQuery] string? dashboardMetric, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25, CancellationToken cancellationToken = default)
    {
        if (!ValidPage(ref page, ref pageSize, out var error)) return error!;
        if (!ValidDateRange(from, to)) return BadRequest(new ApiError("invalid_date_range", "Date range is invalid."));
        if (marketId.HasValue && !await access.CanAccessMarketAsync(User, marketId.Value, cancellationToken))
            return Forbid();
        if (!string.IsNullOrWhiteSpace(paymentMode) &&
            paymentMode is not ("Cash" or "Razorpay" or "Online"))
            return BadRequest(new ApiError("invalid_payment_mode", "Payment mode is invalid."));
        var uid = AccessService.UserId(User);
        var role = AccessService.Role(User);
        var scope = ReceiptScope("r", role,
            await access.IsPheriAuthorizedAsync(uid, cancellationToken));
        string? metricStatus = null;
        string? metricPaymentMode = null;
        DateTime? metricFrom = null;
        DateTime? metricTo = null;
        if (!string.IsNullOrWhiteSpace(dashboardMetric))
        {
            var today = DateTime.Today;
            var monthStart = new DateTime(today.Year, today.Month, 1);
            metricTo = today.AddDays(1);
            switch (dashboardMetric)
            {
                case "today":
                    metricStatus = "Paid";
                    metricFrom = today;
                    break;
                case "month":
                case "paid":
                    metricStatus = "Paid";
                    metricFrom = monthStart;
                    break;
                case "cash":
                    metricStatus = "Paid";
                    metricPaymentMode = "Cash";
                    metricFrom = monthStart;
                    break;
                case "online":
                    metricStatus = "Paid";
                    metricPaymentMode = "Online";
                    metricFrom = monthStart;
                    break;
                case "pending":
                    metricStatus = "Pending";
                    metricTo = null;
                    break;
                default:
                    return BadRequest(new ApiError("invalid_dashboard_metric",
                        "The dashboard metric is not supported."));
            }
        }
        var filters = new List<string>();
        if (!string.IsNullOrWhiteSpace(search))
            filters.Add("(r.ReceiptNumber LIKE @Search OR c.FullName LIKE @Search OR c.MobileNumber LIKE @Search)");
        if (!string.IsNullOrWhiteSpace(status)) filters.Add("r.Status=@Status");
        if (metricStatus is not null) filters.Add("r.Status=@MetricStatus");
        if (marketId.HasValue) filters.Add("r.MarketId=@MarketId");
        if (receiptTypeId.HasValue) filters.Add("r.ReceiptTypeId=@ReceiptTypeId");
        if (paymentMode == "Online") filters.Add("r.PaymentMode<>'Cash'");
        else if (!string.IsNullOrWhiteSpace(paymentMode)) filters.Add("r.PaymentMode=@PaymentMode");
        if (metricPaymentMode == "Online") filters.Add("r.PaymentMode<>'Cash'");
        else if (metricPaymentMode is not null) filters.Add("r.PaymentMode=@MetricPaymentMode");
        if (from.HasValue) filters.Add("r.IssueDate>=@From");
        if (to.HasValue) filters.Add("r.IssueDate<@To");
        if (metricFrom.HasValue) filters.Add("r.IssueDate>=@MetricFrom");
        if (metricTo.HasValue) filters.Add("r.IssueDate<@MetricTo");
        var where = "r.IsDeleted=0" + scope.Sql +
            (filters.Count == 0 ? "" : " AND " + string.Join(" AND ", filters));
        Action<SqlCommand> bind = command =>
        {
            BindScope(command, scope, uid);
            if (!string.IsNullOrWhiteSpace(search))
                command.Parameters.Add("@Search", SqlDbType.NVarChar, 200).Value = $"%{search.Trim()}%";
            if (!string.IsNullOrWhiteSpace(status))
                command.Parameters.Add("@Status", SqlDbType.VarChar, 20).Value = status;
            if (metricStatus is not null)
                command.Parameters.Add("@MetricStatus", SqlDbType.VarChar, 20).Value = metricStatus;
            if (marketId.HasValue)
                command.Parameters.Add("@MarketId", SqlDbType.Int).Value = marketId.Value;
            if (receiptTypeId.HasValue)
                command.Parameters.Add("@ReceiptTypeId", SqlDbType.Int).Value = receiptTypeId.Value;
            if (!string.IsNullOrWhiteSpace(paymentMode) && paymentMode != "Online")
                command.Parameters.Add("@PaymentMode", SqlDbType.VarChar, 20).Value = paymentMode;
            if (metricPaymentMode is not null && metricPaymentMode != "Online")
                command.Parameters.Add("@MetricPaymentMode", SqlDbType.VarChar, 20).Value = metricPaymentMode;
            if (from.HasValue) command.Parameters.Add("@From", SqlDbType.DateTime2).Value = from.Value.ToDateTime(TimeOnly.MinValue);
            if (to.HasValue) command.Parameters.Add("@To", SqlDbType.DateTime2).Value = to.Value.ToDateTime(TimeOnly.MinValue).AddDays(1);
            if (metricFrom.HasValue)
                command.Parameters.Add("@MetricFrom", SqlDbType.DateTime2).Value = metricFrom.Value;
            if (metricTo.HasValue)
                command.Parameters.Add("@MetricTo", SqlDbType.DateTime2).Value = metricTo.Value;
        };
        var total = await db.ScalarAsync<int>(
            $@"SELECT COUNT(*) FROM dbo.New_Receipts r INNER JOIN dbo.Customers c ON c.CustomerId=r.CustomerId
               INNER JOIN dbo.ReceiptTypes rt ON rt.ReceiptTypeId=r.ReceiptTypeId WHERE {where}",
            bind, cancellationToken: cancellationToken);
        var rows = await db.QueryAsync<ReceiptListDto>(
            $@"SELECT r.ReceiptId,r.ReceiptNumber,r.IssueDate,
                      COALESCE(sourceName.MarathiName,c.FullName),m.MarketName,rt.TypeName,u.FullName,
                      r.TotalAmount,r.PaymentMode,r.Status
               FROM dbo.New_Receipts r INNER JOIN dbo.Customers c ON c.CustomerId=r.CustomerId
               INNER JOIN dbo.Markets m ON m.MarketId=r.MarketId
               INNER JOIN dbo.ReceiptTypes rt ON rt.ReceiptTypeId=r.ReceiptTypeId
               INNER JOIN dbo.Users u ON u.UserId=r.EmployeeUserId
               OUTER APPLY
               (
                   SELECT TOP (1) NULLIF(LTRIM(RTRIM(CONCAT_WS(N' ',
                       NULLIF(gm.FirstNameMr,N''),NULLIF(gm.MiddleNameMr,N''),
                       NULLIF(gm.LastNameMr,N'')))),N'') AS MarathiName
                   FROM dbo.GaleOtaCustomerMaster gm
                   WHERE gm.PTNNumber=r.PTNNumber AND gm.IsActive=1
                   ORDER BY gm.CustomerMasterId DESC
               ) sourceName
               WHERE {where} ORDER BY r.IssueDate DESC,r.ReceiptId DESC
               OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY",
            reader => new ReceiptListDto(reader.GetInt64(0), reader.GetString(1), reader.GetDateTime(2),
                reader.GetString(3), reader.GetString(4), reader.GetString(5), reader.GetString(6),
                reader.GetDecimal(7), reader.GetString(8), reader.GetString(9)),
            command =>
            {
                bind(command);
                command.Parameters.Add("@Offset", SqlDbType.Int).Value = (page - 1) * pageSize;
                command.Parameters.Add("@PageSize", SqlDbType.Int).Value = pageSize;
            }, cancellationToken: cancellationToken);
        return Ok(new PagedResponse<ReceiptListDto>(rows, total ?? 0, page, pageSize));
    }

    [HttpGet("receipts/{id:long}")]
    public async Task<IActionResult> Receipt(long id, CancellationToken cancellationToken)
    {
        var uid = AccessService.UserId(User);
        var scope = ReceiptScope("r", AccessService.Role(User),
            await access.IsPheriAuthorizedAsync(uid, cancellationToken));
        var rows = await db.QueryAsync<ReceiptDetailDto>(
            $@"SELECT r.ReceiptId,r.ReceiptNumber,r.IssueDate,r.FinancialYear,
                      COALESCE(sourceName.MarathiName,c.FullName),c.MobileNumber,
                      m.MarketName,rt.TypeName,u.FullName,r.BaseAmount,r.CGSTAmount,r.SGSTAmount,
                      r.ParvanaFeeAmount,r.TotalAmount,r.AmountInWords,r.PaymentMode,r.Status,
                      CASE WHEN p.OtaGaleNo LIKE 'MOB-AUTO-%' THEN NULL ELSE p.OtaGaleNo END,
                      r.ApplicantAddress,fp.BusinessType,fp.LicenseValidFrom,fp.LicenseValidTo,
                      r.Particulars,
                      r.PethId,pm.PethNameMr,pm.PethNameEn,r.ZoneId,z.ZoneName,z.ZoneNameMr,
                      COALESCE(r.PreviousAmountPaid,0)+COALESCE(r.PreviousPendingAmount,0),
                      COALESCE(r.PreviousAmountPaid,0),COALESCE(r.PreviousPendingAmount,0),
                      COALESCE(r.CurrentAmount,r.TotalAmount),COALESCE(r.AmountReceived,0),
                      COALESCE(r.RemainingPendingAmount,0),
                      r.GaleLocationSnapshot,r.GaleOwnerSnapshot,r.OwnerAddressSnapshot,
                      r.OwnerMobileNumberSnapshot,r.OwnerPermanentLocationSnapshot,r.GSTRegisteredSnapshot,r.GSTINSnapshot,
                      r.BankAccountNumberSnapshot,r.AccountHolderNameSnapshot,r.IFSCCodeSnapshot,
                      r.BranchSnapshot,r.RentTypeSnapshot,r.RentAmountSnapshot
               FROM dbo.New_Receipts r INNER JOIN dbo.Customers c ON c.CustomerId=r.CustomerId
               INNER JOIN dbo.Markets m ON m.MarketId=r.MarketId
               INNER JOIN dbo.ReceiptTypes rt ON rt.ReceiptTypeId=r.ReceiptTypeId
               INNER JOIN dbo.Users u ON u.UserId=r.EmployeeUserId
               LEFT JOIN dbo.PropertyDetails p ON p.PropertyId=r.PropertyId
               LEFT JOIN dbo.FeriParvanaPermits fp ON fp.PermitId=r.FeriParvanaPermitId
               LEFT JOIN dbo.PethMaster pm ON pm.PethId=r.PethId
               LEFT JOIN dbo.ZoneMaster z ON z.ZoneId=r.ZoneId
               OUTER APPLY
               (
                   SELECT TOP (1) NULLIF(LTRIM(RTRIM(CONCAT_WS(N' ',
                       NULLIF(gm.FirstNameMr,N''),NULLIF(gm.MiddleNameMr,N''),
                       NULLIF(gm.LastNameMr,N'')))),N'') AS MarathiName
                   FROM dbo.GaleOtaCustomerMaster gm
                   WHERE gm.PTNNumber=r.PTNNumber AND gm.IsActive=1
                   ORDER BY gm.CustomerMasterId DESC
               ) sourceName
               WHERE r.ReceiptId=@Id AND r.IsDeleted=0 {scope.Sql}",
            reader => new ReceiptDetailDto(reader.GetInt64(0), reader.GetString(1), reader.GetDateTime(2),
                reader.GetString(3), reader.GetString(4), reader.GetString(5), reader.GetString(6),
                reader.GetString(7), reader.GetString(8), reader.GetDecimal(9), reader.GetDecimal(10),
                reader.GetDecimal(11), reader.GetDecimal(12), reader.GetDecimal(13), reader.GetString(14),
                reader.GetString(15), reader.GetString(16), NullableString(reader, 17),
                NullableString(reader, 18), NullableString(reader, 19),
                reader.IsDBNull(20) ? null : DateOnly.FromDateTime(reader.GetDateTime(20)),
                reader.IsDBNull(21) ? null : DateOnly.FromDateTime(reader.GetDateTime(21)),
                NullableString(reader, 22))
            {
                PethId = reader.IsDBNull(23) ? null : reader.GetInt32(23),
                PethNameMr = NullableString(reader, 24),
                PethNameEn = NullableString(reader, 25),
                ZoneId = reader.IsDBNull(26) ? null : reader.GetInt32(26),
                ZoneName = NullableString(reader, 27),
                ZoneNameMr = NullableString(reader, 28),
                PreviousAmount = reader.GetDecimal(29),
                PreviousAmountPaid = reader.GetDecimal(30),
                PreviousOutstandingBalance = reader.GetDecimal(31),
                CurrentAmount = reader.GetDecimal(32),
                AmountReceived = reader.GetDecimal(33),
                RemainingPendingAmount = reader.GetDecimal(34),
                GaleLocation = NullableString(reader, 35),
                GaleOwner = NullableString(reader, 36),
                OwnerAddress = NullableString(reader, 37),
                OwnerMobileNumber = NullableString(reader, 38),
                OwnerPermanentLocation = NullableString(reader, 39),
                GstRegistered = reader.IsDBNull(40) ? null : reader.GetBoolean(40),
                Gstin = NullableString(reader, 41),
                BankAccountNumber = NullableString(reader, 42),
                AccountHolderName = NullableString(reader, 43),
                IfscCode = NullableString(reader, 44),
                Branch = NullableString(reader, 45),
                RentType = NullableString(reader, 46),
                RentAmount = reader.IsDBNull(47) ? null : reader.GetDecimal(47)
            },
            command =>
            {
                command.Parameters.Add("@Id", SqlDbType.BigInt).Value = id;
                BindScope(command, scope, uid);
            }, cancellationToken: cancellationToken);
        return rows.Count == 0 ? NotFound() : Ok(rows[0]);
    }

    [HttpGet("receipts/{id:long}/pdf")]
    public async Task<IActionResult> ReceiptPdf(long id, CancellationToken cancellationToken)
    {
        if (!await CanAccessReceiptAsync(id, cancellationToken)) return NotFound();
        var paid = await db.ScalarAsync<int>(
            "SELECT COUNT(*) FROM dbo.New_Receipts WHERE ReceiptId=@Id AND Status='Paid' AND IsDeleted=0",
            command => command.Parameters.Add("@Id", SqlDbType.BigInt).Value = id,
            cancellationToken: cancellationToken);
        if (paid != 1)
            return Conflict(new ApiError("receipt_pdf_unavailable", "Only active, paid receipts have a PDF."));

        if (!TryGetDownloadExpiryDays(configuration["Receipts:DownloadLinkExpiryDays"],
            out var expiryDays))
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new ApiError("receipt_pdf_unavailable", "Receipt download expiry is not configured."));
        var token = await CreateDownloadTokenAsync(id, expiryDays, cancellationToken);
        return await ProxyLegacyPdfAsync(id, token, cancellationToken);
    }

    [AllowAnonymous]
    [HttpGet("receipt-download")]
    public async Task<IActionResult> DownloadReceiptPdf([FromQuery] string token,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token))
            return NotFound();
        var tokenHash = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        var receiptIds = await db.QueryAsync<long>(
            @"SELECT ReceiptId FROM dbo.New_Receipts
              WHERE TokenHash=@TokenHash AND TokenExpiresAt>SYSUTCDATETIME()
                AND Status='Paid' AND IsDeleted=0",
            reader => reader.GetInt64(0),
            command => command.Parameters.Add("@TokenHash", SqlDbType.VarBinary, 32).Value = tokenHash,
            cancellationToken: cancellationToken);
        if (receiptIds.Count != 1) return NotFound();
        await db.ExecuteAsync(
            @"UPDATE dbo.New_Receipts SET LastDownloadedAt=SYSUTCDATETIME()
              WHERE TokenHash=@TokenHash AND TokenExpiresAt>SYSUTCDATETIME()",
            command => command.Parameters.Add("@TokenHash", SqlDbType.VarBinary, 32).Value = tokenHash,
            cancellationToken: cancellationToken);
        return await ProxyLegacyPdfAsync(receiptIds[0], token, cancellationToken);
    }

    [HttpPost("receipts/{id:long}/sms/resend")]
    public async Task<IActionResult> ResendReceiptSms(long id, CancellationToken cancellationToken)
    {
        var role = AccessService.Role(User);
        if (role is not ("SuperAdmin" or "Admin" or "Market Officer") ||
            !await access.HasPermissionAsync(User, "Receipt.SmsResend", cancellationToken))
            return Forbid();
        if (!await CanAccessReceiptAsync(id, cancellationToken)) return NotFound();

        var receiptRows = await db.QueryAsync<(string ReceiptNumber, decimal TotalAmount,
            string MobileNumber)>(
            @"SELECT r.ReceiptNumber,r.TotalAmount,c.MobileNumber
              FROM dbo.New_Receipts r
              INNER JOIN dbo.Customers c ON c.CustomerId=r.CustomerId
              WHERE r.ReceiptId=@Id AND r.Status='Paid' AND r.IsDeleted=0",
            reader => (reader.GetString(0), reader.GetDecimal(1), reader.GetString(2)),
            command => command.Parameters.Add("@Id", SqlDbType.BigInt).Value = id,
            cancellationToken: cancellationToken);
        if (receiptRows.Count != 1)
            return Conflict(new ApiError("receipt_sms_unavailable", "Only active, paid receipts can be sent by SMS."));
        var aclSettings = new[]
        {
            configuration["Sms:Acl:AppId"],
            configuration["Sms:Acl:UserId"],
            configuration["Sms:Acl:Password"],
            configuration["Sms:Acl:Sender"],
            configuration["Sms:Acl:DltTemplateId"]
        };
        if (!string.Equals(configuration["Sms:Mode"], "Live", StringComparison.OrdinalIgnoreCase) ||
            aclSettings.Any(string.IsNullOrWhiteSpace))
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new ApiError("sms_unavailable", "Live ACL SMS is not configured."));

        var publicBaseUri = GetPublicBaseUri(configuration["Receipts:PublicBaseUrl"]);
        if (publicBaseUri is null || publicBaseUri.Scheme != Uri.UriSchemeHttps)
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new ApiError("receipt_url_unavailable", "Configure an HTTPS receipt download address."));
        if (!TryGetDownloadExpiryDays(configuration["Receipts:DownloadLinkExpiryDays"], out var expiryDays))
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new ApiError("receipt_url_unavailable", "Configure a receipt download link expiry between 1 and 3650 days."));

        var downloadToken = await CreateDownloadTokenAsync(id, expiryDays, cancellationToken);
        var downloadUrl = new Uri(publicBaseUri,
            "api/v1/receipt-download?token=" + Uri.EscapeDataString(downloadToken)).AbsoluteUri;
        var row = receiptRows[0];
        var message = "Mandai receipt " + row.ReceiptNumber + " paid. Amount Rs." +
            row.TotalAmount.ToString("0.00", CultureInfo.InvariantCulture) +
            ". Download PDF: " + downloadUrl;

        var notificationId = await CreateResendNotificationAsync(id, row.MobileNumber, cancellationToken);
        var digits = new string(row.MobileNumber.Where(char.IsDigit).ToArray());
        if (digits.Length == 12 && digits.StartsWith("91", StringComparison.Ordinal))
            digits = digits[2..];
        if (digits.Length != 10)
        {
            await CompleteSmsNotificationAsync(notificationId, false, "INVALID_MOBILE", cancellationToken);
            return BadRequest(new ApiError("sms_invalid_mobile", "The receipt has an invalid mobile number."));
        }

        var form = new Dictionary<string, string>
        {
            ["appid"] = aclSettings[0]!,
            ["userId"] = aclSettings[1]!,
            ["pass"] = aclSettings[2]!,
            ["contenttype"] = "1",
            ["from"] = aclSettings[3]!,
            ["to"] = "91" + digits,
            ["text"] = message,
            ["alert"] = "1",
            ["selfid"] = "true",
            ["dlrreq"] = "true",
            ["dtm"] = aclSettings[4]!
        };
        try
        {
            using var content = new FormUrlEncodedContent(form);
            using var response = await clients.CreateClient(nameof(ApiController)).PostAsync(
                "https://push3.aclgateway.com/servlet/com.aclwireless.pushconnectivity.listeners.TextListener",
                content, cancellationToken);
            var providerResponse = await response.Content.ReadAsStringAsync(cancellationToken);
            var sent = response.IsSuccessStatusCode;
            await CompleteSmsNotificationAsync(
                notificationId, sent, Limit(providerResponse, 1000), cancellationToken);
            return sent
                ? Ok(new { message = "Receipt PDF link sent by SMS." })
                : StatusCode(StatusCodes.Status502BadGateway,
                    new ApiError("sms_delivery_failed", "The ACL SMS provider did not accept the message."));
        }
        catch (HttpRequestException)
        {
            await CompleteSmsNotificationAsync(
                notificationId, false, "SMS_PROVIDER_UNAVAILABLE", cancellationToken);
            return StatusCode(StatusCodes.Status502BadGateway,
                new ApiError("sms_delivery_failed", "The ACL SMS provider could not be reached."));
        }
    }

    [HttpPost("receipts")]
    public async Task<IActionResult> CreateReceipt(
        CreateReceiptRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        if (!await access.CanCreateReceiptAsync(User, cancellationToken))
            return Forbid();
        if (!RequestIdempotencyService.IsValidKey(idempotencyKey))
            return BadRequest(new ApiError("idempotency_key_required",
                "A valid Idempotency-Key header is required."));
        if (string.IsNullOrWhiteSpace(request.CustomerName) ||
            request.CustomerName.Trim().Length > 150 ||
            OtpService.NormalizeMobile(request.CustomerMobile).Length != 10 ||
            (request.PtnNumber?.Trim().Length ?? 0) > 30 ||
            (request.PropertyNumber?.Trim().Length ?? 0) > 30 ||
            (request.ApplicantAddress?.Trim().Length ?? 0) > 500 ||
            (request.BusinessType?.Trim().Length ?? 0) > 150 ||
            (request.Particulars?.Trim().Length ?? 0) > 300)
            return BadRequest(new ApiError("invalid_customer", "Customer name and a valid mobile number are required."));
        var masterSelectionError = await ValidatePethAndZoneAsync(request.PethId, request.ZoneId, cancellationToken);
        if (masterSelectionError is not null) return BadRequest(masterSelectionError);
        if (!ReceiptPricing.IsValidBaseAmount(request.BaseAmount))
            return BadRequest(new ApiError("invalid_base_amount",
                "Enter a positive amount with no more than two decimal places."));
        if (!await access.CanAccessMarketAsync(User, request.MarketId, cancellationToken))
            return Forbid();
        var userId = AccessService.UserId(User);
        var typeRows = await db.QueryAsync<(string Name, decimal? Base, decimal? Cgst, decimal? Sgst, int? AccountHead)>(
            @"SELECT TypeName,FixedBaseAmount,FixedCGSTAmount,FixedSGSTAmount,FixedAccountHeadId
              FROM dbo.ReceiptTypes WHERE ReceiptTypeId=@Id AND IsActive=1",
            reader => (reader.GetString(0), reader.IsDBNull(1) ? null : reader.GetDecimal(1),
                reader.IsDBNull(2) ? null : reader.GetDecimal(2), reader.IsDBNull(3) ? null : reader.GetDecimal(3),
                reader.IsDBNull(4) ? null : reader.GetInt32(4)),
            command => command.Parameters.Add("@Id", SqlDbType.Int).Value = request.ReceiptTypeId,
            cancellationToken: cancellationToken);
        if (typeRows.Count == 0 || !await access.CanViewTypeAsync(User, typeRows[0].Name, cancellationToken))
            return Forbid();
        var type = typeRows[0];
        var normalizedType = type.Name.Trim().ToLowerInvariant();
        var isPheri = AccessService.IsPheriType(normalizedType);
        var fieldError = await receiptFieldConfiguration.ValidateRequiredAsync(
            request, type.Name, "Cash", cancellationToken);
        if (fieldError is not null) return UnprocessableEntity(fieldError);
        var ptnError = await customerPtnLookup.ValidateReceiptAsync(
            request, type.Name, true, cancellationToken);
        if (ptnError is not null) return UnprocessableEntity(ptnError);
        if (isPheri && (string.IsNullOrWhiteSpace(request.ApplicantAddress) ||
            string.IsNullOrWhiteSpace(request.BusinessType) || string.IsNullOrWhiteSpace(request.Particulars) ||
            request.LicenseValidFrom is null || type.AccountHead is null))
            return UnprocessableEntity(new ApiError("pheri_details_required",
                "Pheri Parvana requires applicant address, business type, particulars, validity date, and configured account head."));

        var marketExists = await db.ScalarAsync<int>(
            "SELECT COUNT(*) FROM dbo.Markets WHERE MarketId=@Id AND IsActive=1",
            command => command.Parameters.Add("@Id", SqlDbType.Int).Value = request.MarketId,
            cancellationToken: cancellationToken);
        if (marketExists != 1) return BadRequest(new ApiError("market_inactive", "Select an active market."));

        var requestHash = RequestIdempotencyService.ComputeRequestHash(request);
        var existingRequest = await requestIdempotency.FindAsync(
            userId, RequestIdempotencyService.CashReceiptOperation, idempotencyKey!,
            null, null, false, cancellationToken);
        var replay = ReplayCashReceipt(existingRequest, requestHash);
        if (replay is not null) return replay;

        ReceiptPrice price;
        string? baseAmountOverrideReason = null;
        if (normalizedType is "ota" or "gale" or "khulijaga")
        {
            var pricing = await market2ReceiptPricing.GetPriceAsync(
                request.MarketId, type.Name, request.PtnNumber, request.PropertyNumber,
                request.BaseAmount, cancellationToken);
            if (pricing.Failure != Market2ReceiptPricingFailure.None)
                return Market2PricingError(pricing.Failure, type.Name);
            price = pricing.Price!;
        }
        else if (normalizedType == "hawker")
        {
            price = ReceiptPricing.CalculateHawker();
        }
        else if (isPheri)
        {
            var mayOverrideFixedAmount = await access.HasPermissionAsync(User, "Rate.Manage", cancellationToken);
            var pheriPrice = ReceiptPricing.CalculatePheri(type.Base, type.Cgst, type.Sgst,
                request.BaseAmount, mayOverrideFixedAmount);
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
            return Forbid();
        }

        await using var connection = await db.OpenAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        try
        {
            existingRequest = await requestIdempotency.FindAsync(
                userId, RequestIdempotencyService.CashReceiptOperation, idempotencyKey!,
                connection, transaction, true, cancellationToken);
            replay = ReplayCashReceipt(existingRequest, requestHash);
            if (replay is not null)
            {
                await transaction.RollbackAsync(cancellationToken);
                return replay;
            }

            await requestIdempotency.InsertAsync(
                userId, RequestIdempotencyService.CashReceiptOperation, idempotencyKey!,
                requestHash, connection, transaction, cancellationToken);
            var created = await CreatePaidReceiptAsync(
                request, userId, type.Name, type.AccountHead, price, isPheri,
                "Cash", null, null, cancellationToken, connection, transaction,
                baseAmountOverrideReason, receiptIdempotencyKey: idempotencyKey);
            await requestIdempotency.CompleteAsync(
                userId, RequestIdempotencyService.CashReceiptOperation, idempotencyKey!,
                requestHash, RequestIdempotencyService.SerializeResponse(created),
                connection, transaction, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return CreatedAtAction(nameof(Receipt), new { id = created.ReceiptId }, created);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    [HttpPost("receipts/{id:long}/void")]
    public async Task<IActionResult> VoidReceipt(long id, VoidReceiptRequest request, CancellationToken cancellationToken)
    {
        if (AccessService.Role(User) != "SuperAdmin") return Forbid();
        if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length > 300)
            return BadRequest(new ApiError("invalid_reason", "A reason of at most 300 characters is required."));
        if (!await CanAccessReceiptAsync(id, cancellationToken)) return NotFound();
        await using var connection = await db.OpenAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);
        var changed = await db.ExecuteAsync(
            @"UPDATE dbo.New_Receipts SET Status='Void',VoidReason=@Reason,VoidedBy=@UserId,
                UpdatedAt=SYSUTCDATETIME()
              WHERE ReceiptId=@Id AND IsDeleted=0 AND Status<>'Void'",
            command =>
            {
                command.Parameters.Add("@Reason", SqlDbType.NVarChar, 300).Value = request.Reason.Trim();
                command.Parameters.Add("@UserId", SqlDbType.Int).Value = AccessService.UserId(User);
                command.Parameters.Add("@Id", SqlDbType.BigInt).Value = id;
            }, connection, transaction, cancellationToken);
        if (changed == 0)
        {
            await transaction.RollbackAsync(cancellationToken);
            return NotFound();
        }
        await WriteAuditEventAsync(connection, transaction, id, "VOID", "Receipt voided by an administrator.", cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return NoContent();
    }

    [HttpDelete("receipts/{id:long}")]
    public async Task<IActionResult> DeleteReceipt(long id, CancellationToken cancellationToken)
    {
        if (AccessService.Role(User) != "SuperAdmin") return Forbid();
        if (!await CanAccessReceiptAsync(id, cancellationToken)) return NotFound();
        await using var connection = await db.OpenAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);
        var changed = await db.ExecuteAsync(
            @"UPDATE dbo.New_Receipts SET IsDeleted=1,DeletedAt=SYSUTCDATETIME(),UpdatedAt=SYSUTCDATETIME()
              WHERE ReceiptId=@Id AND IsDeleted=0",
            command => command.Parameters.Add("@Id", SqlDbType.BigInt).Value = id,
            connection, transaction, cancellationToken);
        if (changed == 0)
        {
            await transaction.RollbackAsync(cancellationToken);
            return NotFound();
        }
        await WriteAuditEventAsync(connection, transaction, id, "DELETE", "Receipt soft-deleted by an administrator.", cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("reports")]
    public async Task<IActionResult> Reports([FromQuery] DateOnly? from, [FromQuery] DateOnly? to,
        [FromQuery] string reportType = "date-wise", [FromQuery] int? marketId = null,
        [FromQuery] int? employeeId = null, [FromQuery] string? roleName = null,
        [FromQuery] string? groupBy = null, [FromQuery] string? reportFilter = null,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 25,
        CancellationToken cancellationToken = default)
    {
        if (!from.HasValue || !to.HasValue || !ValidDateRange(from, to) ||
            to.Value.DayNumber - from.Value.DayNumber > 366)
            return BadRequest(new ApiError("invalid_date_range", "Report range must be valid and no longer than 367 days."));
        if (!ValidPage(ref page, ref pageSize, out var pagingError)) return pagingError!;
        var options = ReportQueryOptions.TryCreate(reportType, groupBy, reportFilter);
        if (options is null)
            return BadRequest(new ApiError("invalid_report_type", "The requested report type or grouping is not supported."));
        if (!await access.HasPermissionAsync(User, "Report.View", cancellationToken))
            return Forbid();
        if (marketId.HasValue && !await access.CanAccessMarketAsync(User, marketId.Value, cancellationToken))
            return Forbid();

        var uid = AccessService.UserId(User);
        var role = AccessService.Role(User);
        var marketScoped = role != "SuperAdmin" &&
            !await access.HasPermissionAsync(User, "Market.Manage", cancellationToken);
        var mayViewReceipts = await access.HasPermissionAsync(User, "Receipt.View", cancellationToken);
        var mayViewPheri = await access.IsPheriAuthorizedAsync(uid, cancellationToken) ||
            await access.HasPermissionAsync(User, "PheriParvana.View", cancellationToken);
        var scope = ReportReceiptScope("r", role, mayViewReceipts, mayViewPheri, marketScoped);
        var filters = new List<string>
        {
            "r.IsDeleted=0",
            "r.IssueDate>=@From",
            "r.IssueDate<@To",
            options.FilterExpression
        };
        if (scope.Sql.Length > 0) filters.Add(scope.Sql[5..]);
        if (marketId.HasValue) filters.Add("r.MarketId=@MarketId");
        if (employeeId.HasValue) filters.Add("r.EmployeeUserId=@EmployeeId");
        if (!string.IsNullOrWhiteSpace(roleName))
            filters.Add(@"EXISTS (
                SELECT 1 FROM dbo.Users ru
                INNER JOIN dbo.Roles rr ON rr.RoleId=ru.RoleId
                WHERE ru.UserId=r.EmployeeUserId AND rr.RoleName=@RoleName)");
        var where = string.Join(" AND ", filters);

        Action<SqlCommand> bind = command =>
        {
            command.Parameters.Add("@From", SqlDbType.DateTime2).Value =
                from.Value.ToDateTime(TimeOnly.MinValue);
            command.Parameters.Add("@To", SqlDbType.DateTime2).Value =
                to.Value.ToDateTime(TimeOnly.MinValue).AddDays(1);
            if (marketId.HasValue)
                command.Parameters.Add("@MarketId", SqlDbType.Int).Value = marketId.Value;
            if (employeeId.HasValue)
                command.Parameters.Add("@EmployeeId", SqlDbType.Int).Value = employeeId.Value;
            if (!string.IsNullOrWhiteSpace(roleName))
                command.Parameters.Add("@RoleName", SqlDbType.NVarChar, 50).Value = roleName.Trim();
            BindScope(command, scope, uid);
        };
        var totalsRows = await db.QueryAsync<(decimal TotalAmount, long ReceiptCount, decimal BaseAmount,
            decimal CgstAmount, decimal SgstAmount, decimal ParvanaFeeAmount)>(
            $@"SELECT COALESCE(SUM({options.AmountExpression}),0),COUNT_BIG(*),
                      COALESCE(SUM(r.BaseAmount),0),COALESCE(SUM(r.CGSTAmount),0),
                      COALESCE(SUM(r.SGSTAmount),0),COALESCE(SUM(r.ParvanaFeeAmount),0)
               FROM dbo.New_Receipts r
               INNER JOIN dbo.ReceiptTypes rt ON rt.ReceiptTypeId=r.ReceiptTypeId
               INNER JOIN dbo.Users u ON u.UserId=r.EmployeeUserId
               INNER JOIN dbo.Markets m ON m.MarketId=r.MarketId
               WHERE {where}",
            reader => (reader.GetDecimal(0), reader.GetInt64(1), reader.GetDecimal(2),
                reader.GetDecimal(3), reader.GetDecimal(4), reader.GetDecimal(5)),
            bind, cancellationToken: cancellationToken);
        var totalCount = await db.ScalarAsync<int>(
            $@"SELECT COUNT(*) FROM (
                 SELECT {options.GroupExpression} AS SummaryKey
                 FROM dbo.New_Receipts r
                 INNER JOIN dbo.ReceiptTypes rt ON rt.ReceiptTypeId=r.ReceiptTypeId
                 INNER JOIN dbo.Users u ON u.UserId=r.EmployeeUserId
                 INNER JOIN dbo.Markets m ON m.MarketId=r.MarketId
                 WHERE {where}
                 GROUP BY {options.GroupByExpression}
               ) grouped",
            bind, cancellationToken: cancellationToken);
        var rows = await db.QueryAsync<ReportRowDto>(
            $@"SELECT {options.GroupExpression} AS SummaryKey,
                      COALESCE(SUM({options.AmountExpression}),0) AS TotalAmount,
                      COUNT(*) AS ReceiptCount,
                      COALESCE(SUM(r.CGSTAmount),0) AS CgstAmount,
                      COALESCE(SUM(r.SGSTAmount),0) AS SgstAmount,
                      COALESCE(SUM(r.BaseAmount),0) AS BaseAmount,
                      COALESCE(SUM(r.ParvanaFeeAmount),0) AS ParvanaFeeAmount,
                      MAX(m.MarketName) AS MarketName,MAX(u.FullName) AS EmployeeName,
                      MAX(r.PaymentMode) AS PaymentMode,MAX(r.Status) AS Status
               FROM dbo.New_Receipts r
               INNER JOIN dbo.ReceiptTypes rt ON rt.ReceiptTypeId=r.ReceiptTypeId
               INNER JOIN dbo.Users u ON u.UserId=r.EmployeeUserId
               INNER JOIN dbo.Markets m ON m.MarketId=r.MarketId
               WHERE {where}
               GROUP BY {options.GroupByExpression} ORDER BY {options.OrderByExpression}
               OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY",
            reader => new ReportRowDto(reader.GetString(0), reader.GetDecimal(1),
                reader.GetInt32(2), reader.GetDecimal(3), reader.GetDecimal(4),
                NullableString(reader, 7), NullableString(reader, 8), NullableString(reader, 9))
            {
                BaseAmount = reader.GetDecimal(5),
                ParvanaFeeAmount = reader.GetDecimal(6),
                Status = NullableString(reader, 10)
            },
            command =>
            {
                bind(command);
                command.Parameters.Add("@Offset", SqlDbType.Int).Value = (page - 1) * pageSize;
                command.Parameters.Add("@PageSize", SqlDbType.Int).Value = pageSize;
            }, cancellationToken: cancellationToken);
        var totals = totalsRows.SingleOrDefault();
        return Ok(new ReportResponse(rows, totalCount ?? 0, page, pageSize, totals.TotalAmount)
        {
            ReceiptCount = totals.ReceiptCount,
            BaseAmount = totals.BaseAmount,
            CgstAmount = totals.CgstAmount,
            SgstAmount = totals.SgstAmount,
            ParvanaFeeAmount = totals.ParvanaFeeAmount,
            ReportFilter = options.ReportFilter,
            GroupBy = options.GroupBy
        });
    }

    [HttpGet("audit-logs")]
    public async Task<IActionResult> AuditLogs([FromQuery] DateOnly? from, [FromQuery] DateOnly? to,
        [FromQuery] string? employee, [FromQuery] string? module, [FromQuery] string? action,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        if (AccessService.Role(User) is not ("SuperAdmin" or "Admin")) return Forbid();
        if (!ValidPage(ref page, ref pageSize, out var error)) return error!;
        if (!ValidDateRange(from, to)) return BadRequest(new ApiError("invalid_date_range", "Date range is invalid."));
        var filters = new List<string> { "1=1" };
        if (from.HasValue) filters.Add("a.Timestamp>=@From");
        if (to.HasValue) filters.Add("a.Timestamp<@To");
        if (!string.IsNullOrWhiteSpace(employee))
            filters.Add("(a.UserNameSnapshot LIKE @Employee OR CONVERT(varchar(20),a.EmployeeId)=@Employee)");
        if (!string.IsNullOrWhiteSpace(module)) filters.Add("a.ModuleName LIKE @Module");
        if (!string.IsNullOrWhiteSpace(action)) filters.Add("a.Action LIKE @Action");
        var where = string.Join(" AND ", filters);
        Action<SqlCommand> bind = command =>
        {
            if (from.HasValue) command.Parameters.Add("@From", SqlDbType.DateTime2).Value = from.Value.ToDateTime(TimeOnly.MinValue);
            if (to.HasValue) command.Parameters.Add("@To", SqlDbType.DateTime2).Value = to.Value.ToDateTime(TimeOnly.MinValue).AddDays(1);
            if (!string.IsNullOrWhiteSpace(employee))
            {
                command.Parameters.Add("@Employee", SqlDbType.NVarChar, 150).Value = employee.Trim();
                command.Parameters["@Employee"].Value = $"%{employee.Trim()}%";
            }
            if (!string.IsNullOrWhiteSpace(module))
                command.Parameters.Add("@Module", SqlDbType.NVarChar, 100).Value = $"%{module.Trim()}%";
            if (!string.IsNullOrWhiteSpace(action))
                command.Parameters.Add("@Action", SqlDbType.VarChar, 50).Value = $"%{action.Trim()}%";
        };
        var count = await db.ScalarAsync<int>($"SELECT COUNT(*) FROM dbo.AuditLogs a WHERE {where}",
            bind, cancellationToken: cancellationToken);
        var rows = await db.QueryAsync<AuditLogDto>(
            $@"SELECT a.AuditLogId,a.Timestamp,COALESCE(a.UserNameSnapshot,u.FullName),a.UserRoleSnapshot,
                      a.ModuleName,a.Action,a.EntityType,a.EntityId,a.Description,a.Success,a.FailureReason
               FROM dbo.AuditLogs a LEFT JOIN dbo.Users u ON u.UserId=a.UserId
               WHERE {where} ORDER BY a.Timestamp DESC,a.AuditLogId DESC
               OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY",
            reader => new AuditLogDto(reader.GetInt64(0), reader.GetDateTime(1), NullableString(reader, 2),
                NullableString(reader, 3), reader.GetString(4), reader.GetString(5), reader.GetString(6),
                NullableString(reader, 7), NullableString(reader, 8), reader.GetBoolean(9), NullableString(reader, 10)),
            command =>
            {
                bind(command);
                command.Parameters.Add("@Offset", SqlDbType.Int).Value = (page - 1) * pageSize;
                command.Parameters.Add("@PageSize", SqlDbType.Int).Value = pageSize;
            }, cancellationToken: cancellationToken);
        return Ok(new PagedResponse<AuditLogDto>(rows, count ?? 0, page, pageSize));
    }

    private async Task<AuthenticatedUserDto> UserDtoAsync(
        (int Id, int Serial, string Name, string Mobile, string Role) user,
        CancellationToken cancellationToken)
    {
        var permissions = await db.QueryAsync<string>(
            @"SELECT p.PermissionCode FROM dbo.RolePermissions rp
              INNER JOIN dbo.Permissions p ON p.PermissionId=rp.PermissionId
              INNER JOIN dbo.Roles r ON r.RoleId=rp.RoleId
              WHERE r.RoleName=@Role AND r.IsActive=1 AND p.IsActive=1 ORDER BY p.PermissionCode",
            reader => reader.GetString(0),
            command => command.Parameters.Add("@Role", SqlDbType.NVarChar, 50).Value = user.Role,
            cancellationToken: cancellationToken);
        var markets = await db.QueryAsync<AssignedMarketDto>(
            @"SELECT m.MarketId,m.MarketName,ema.IsPrimary FROM dbo.EmployeeMarketAssignment ema
              INNER JOIN dbo.Markets m ON m.MarketId=ema.MarketId
              WHERE ema.UserId=@UserId AND ema.IsActive=1
                AND (ema.AssignedTo IS NULL OR ema.AssignedTo>=CAST(SYSUTCDATETIME() AS DATE))
              ORDER BY ema.IsPrimary DESC,m.MarketName",
            reader => new AssignedMarketDto(reader.GetInt32(0), reader.GetString(1), reader.GetBoolean(2)),
            command => command.Parameters.Add("@UserId", SqlDbType.Int).Value = user.Id,
            cancellationToken: cancellationToken);
        return new AuthenticatedUserDto(user.Id, user.Serial, user.Name, user.Mobile, user.Role, permissions, markets);
    }

    private IActionResult? ReplayCashReceipt(IdempotencyRecord? existing, byte[] requestHash)
    {
        if (existing is null) return null;
        if (!RequestIdempotencyService.MatchesRequestHash(existing, requestHash))
            return Conflict(new ApiError("idempotency_key_reused",
                "This Idempotency-Key was already used with a different receipt request."));
        if (existing.Status != "Completed" || existing.ResponseJson is null)
            return Conflict(new ApiError("idempotency_request_in_progress",
                "The earlier receipt request is still processing."));

        var created = RequestIdempotencyService.DeserializeResponse<ReceiptCreatedDto>(
            existing.ResponseJson);
        return CreatedAtAction(nameof(Receipt), new { id = created.ReceiptId }, created);
    }

    internal async Task<ReceiptCreatedDto> CreatePaidReceiptAsync(CreateReceiptRequest request, int userId,
        string typeName, int? accountHeadId, ReceiptPrice price, bool isPheri, string paymentMode,
        string? paymentId, string? gatewayResponseJson, CancellationToken cancellationToken,
        string? baseAmountOverrideReason = null, string? paymentOrderId = null,
        string? receiptIdempotencyKey = null)
    {
        await using var connection = await db.OpenAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        try
        {
            var created = await CreatePaidReceiptAsync(request, userId, typeName, accountHeadId, price,
                isPheri, paymentMode, paymentId, gatewayResponseJson, cancellationToken, connection,
                transaction, baseAmountOverrideReason, paymentOrderId, receiptIdempotencyKey);
            await transaction.CommitAsync(cancellationToken);
            return created;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    internal async Task<ReceiptCreatedDto> CreatePaidReceiptAsync(CreateReceiptRequest request, int userId,
        string typeName, int? accountHeadId, ReceiptPrice price, bool isPheri, string paymentMode,
        string? paymentId, string? gatewayResponseJson, CancellationToken cancellationToken,
        SqlConnection connection, SqlTransaction transaction, string? baseAmountOverrideReason = null,
        string? paymentOrderId = null, string? receiptIdempotencyKey = null)
    {
        var ptnError = await customerPtnLookup.ValidateReceiptAsync(
            request, typeName, true, cancellationToken, connection, transaction);
        if (ptnError is not null)
            throw new ReceiptValidationException(ptnError.Code, ptnError.Message);
        var pethId = request.PethId
            ?? throw new ReceiptValidationException("peth_required", "Select an active Peth.");
        var activePeth = await db.ScalarAsync<int>(
            @"SELECT COUNT(*) FROM dbo.PethMaster WITH (UPDLOCK,HOLDLOCK)
              WHERE PethId=@Id AND IsActive=1",
            command => command.Parameters.Add("@Id", SqlDbType.Int).Value = pethId,
            connection, transaction, cancellationToken);
        var activeZone = request.ZoneId.HasValue
            ? await db.ScalarAsync<int>(
                @"SELECT COUNT(*) FROM dbo.ZoneMaster WITH (UPDLOCK,HOLDLOCK)
                  WHERE ZoneId=@Id AND IsActive=1",
                command => command.Parameters.Add("@Id", SqlDbType.Int).Value = request.ZoneId.Value,
                connection, transaction, cancellationToken)
            : 1;
        if (activePeth != 1)
            throw new ReceiptValidationException("peth_inactive", "Select an active Peth.");
        if (activeZone != 1)
            throw new ReceiptValidationException("zone_inactive", "Select an active Zone or leave it blank.");
        var pethNames = await db.QueryAsync<(string NameMr, string NameEn)>(
            "SELECT PethNameMr,PethNameEn FROM dbo.PethMaster WHERE PethId=@Id",
            reader => (reader.GetString(0), reader.GetString(1)),
            command => command.Parameters.Add("@Id", SqlDbType.Int).Value = pethId,
            connection, transaction, cancellationToken);
        var mobile = OtpService.NormalizeMobile(request.CustomerMobile);
        var matchingCustomers = await db.QueryAsync<int>(
            @"SELECT TOP (2) CustomerId FROM dbo.Customers WITH (UPDLOCK,HOLDLOCK)
              WHERE MobileNumber=@Mobile ORDER BY CustomerId",
            reader => reader.GetInt32(0),
            command => command.Parameters.Add("@Mobile", SqlDbType.VarChar, 10).Value = mobile,
            connection, transaction, cancellationToken);
        if (matchingCustomers.Count > 1)
            throw new ReceiptValidationException("customer_mobile_ambiguous",
                "Several customers share this mobile number. Select the correct customer before continuing.");
        int customerId;
        if (matchingCustomers.Count == 1)
        {
            customerId = matchingCustomers[0];
        }
        else
        {
            customerId = await db.ScalarAsync<int>(
                @"INSERT INTO dbo.Customers(MobileNumber,FullName)
                      OUTPUT INSERTED.CustomerId VALUES(@Mobile,@Name)",
                command =>
                {
                    command.Parameters.Add("@Mobile", SqlDbType.VarChar, 10).Value = mobile;
                    command.Parameters.Add("@Name", SqlDbType.NVarChar, 150).Value = request.CustomerName.Trim();
                }, connection, transaction, cancellationToken) ?? throw new InvalidOperationException();
        }

        var propertyNumber = isPheri
            ? "FERI-PARVANA-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()
            : request.PropertyNumber!.Trim();
        var propertyId = await db.ScalarAsync<int>(
            @"SELECT PropertyId FROM dbo.PropertyDetails WITH (UPDLOCK,HOLDLOCK)
                  WHERE MarketId=@Market AND OtaGaleNo=@Property",
            command =>
            {
                command.Parameters.Add("@Market", SqlDbType.Int).Value = request.MarketId;
                command.Parameters.Add("@Property", SqlDbType.VarChar, 30).Value = propertyNumber!;
            }, connection, transaction, cancellationToken);
        var propertyWasMapped = propertyId.HasValue;
        if (!propertyId.HasValue)
        {
            propertyId = await db.ScalarAsync<int>(
                @"INSERT INTO dbo.PropertyDetails(CustomerId,MarketId,OtaGaleNo)
                      OUTPUT INSERTED.PropertyId VALUES(@Customer,@Market,@Property)",
                command =>
                {
                    command.Parameters.Add("@Customer", SqlDbType.Int).Value = customerId;
                    command.Parameters.Add("@Market", SqlDbType.Int).Value = request.MarketId;
                    command.Parameters.Add("@Property", SqlDbType.VarChar, 30).Value = propertyNumber!;
                }, connection, transaction, cancellationToken);
        }

        var previous = propertyWasMapped
            ? await receiptFinancialSummary.GetForPropertyAsync(
                customerId, propertyId!.Value, cancellationToken, connection, transaction)
            : await receiptFinancialSummary.GetForPtnAsync(
                request.MarketId, request.PtnNumber, cancellationToken, connection, transaction);
        var totalPayable = price.TotalAmount + previous.PreviousOutstandingBalance;
        var amountReceived = request.AmountReceived ?? totalPayable;
        if (!ReceiptPricing.IsValidAmountReceived(amountReceived, totalPayable))
            throw new ReceiptValidationException("amount_received_invalid",
                "Amount received must be greater than zero and no more than the total payable amount.");
        if (paymentMode == "Razorpay" &&
            (string.IsNullOrWhiteSpace(paymentId) || string.IsNullOrWhiteSpace(paymentOrderId)))
            throw new InvalidOperationException("The verified Razorpay payment and order identifiers are required.");
        GalePropertySnapshot? galeSnapshot = null;
        if (typeName.Equals("Gale", StringComparison.OrdinalIgnoreCase) ||
            typeName.Equals("Ota", StringComparison.OrdinalIgnoreCase))
        {
            var hasPropertyDetailsUpdate =
                request.GstRegistered.HasValue ||
                !string.IsNullOrWhiteSpace(request.Gstin) ||
                !string.IsNullOrWhiteSpace(request.BankAccountNumber) ||
                !string.IsNullOrWhiteSpace(request.AccountHolderName) ||
                !string.IsNullOrWhiteSpace(request.IfscCode) ||
                !string.IsNullOrWhiteSpace(request.Branch);
            if (hasPropertyDetailsUpdate &&
                !await access.HasPermissionAsync(
                    User, "Property.Sensitive.Manage", cancellationToken))
                throw new ReceiptValidationException("property_sensitive_manage_forbidden",
                    "Your role cannot update sensitive Gale property details.");
            if (hasPropertyDetailsUpdate)
            {
                var gstin = request.Gstin?.Trim().ToUpperInvariant();
                var ifscCode = request.IfscCode?.Trim().ToUpperInvariant();
                var bankAccountNumber = request.BankAccountNumber?.Trim();
                if ((request.GstRegistered == true && !IsValidGstin(gstin)) ||
                    (request.GstRegistered != true && !string.IsNullOrWhiteSpace(gstin)))
                    throw new ReceiptValidationException("gale_gstin_invalid",
                        "GSTIN is required when GST Registered is Yes and cannot be stored otherwise.");
                if (!IsValidIfsc(ifscCode))
                    throw new ReceiptValidationException("gale_ifsc_invalid",
                        "Enter a valid 11-character IFSC code, or leave it blank.");
                if (!IsValidBankAccount(bankAccountNumber))
                    throw new ReceiptValidationException("gale_bank_account_invalid",
                        "Enter a valid bank account number, or leave it blank.");
                await db.ExecuteAsync(
                    @"UPDATE dbo.PropertyDetails
                      SET GSTRegistered=@GstRegistered,GSTIN=@Gstin,
                          BankAccountNumber=@BankAccountNumber,
                          AccountHolderName=@AccountHolderName,
                          IFSCCode=@IfscCode,Branch=@Branch
                      WHERE PropertyId=@PropertyId AND MarketId=@MarketId",
                    command =>
                    {
                        command.Parameters.Add("@GstRegistered", SqlDbType.Bit).Value =
                            (object?)request.GstRegistered ?? DBNull.Value;
                        command.Parameters.Add("@Gstin", SqlDbType.VarChar, 15).Value =
                            string.IsNullOrWhiteSpace(gstin) ? DBNull.Value : gstin;
                        command.Parameters.Add("@BankAccountNumber", SqlDbType.VarChar, 18).Value =
                            string.IsNullOrWhiteSpace(bankAccountNumber)
                                ? DBNull.Value : bankAccountNumber;
                        command.Parameters.Add("@AccountHolderName", SqlDbType.NVarChar, 150).Value =
                            string.IsNullOrWhiteSpace(request.AccountHolderName)
                                ? DBNull.Value : request.AccountHolderName!.Trim();
                        command.Parameters.Add("@IfscCode", SqlDbType.VarChar, 11).Value =
                            string.IsNullOrWhiteSpace(ifscCode) ? DBNull.Value : ifscCode;
                        command.Parameters.Add("@Branch", SqlDbType.NVarChar, 150).Value =
                            string.IsNullOrWhiteSpace(request.Branch)
                                ? DBNull.Value : request.Branch!.Trim();
                        command.Parameters.Add("@PropertyId", SqlDbType.Int).Value = propertyId!.Value;
                        command.Parameters.Add("@MarketId", SqlDbType.Int).Value = request.MarketId;
                    }, connection, transaction, cancellationToken);
            }
            var snapshots = await db.QueryAsync<GalePropertySnapshot>(
                @"SELECT OtaGaleNo,GaleLocation,GaleOwner,OwnerAddress,OwnerMobileNumber,
                         OwnerPermanentLocation,
                         GSTRegistered,GSTIN,BankAccountNumber,AccountHolderName,
                         IFSCCode,Branch,RentType,RentAmount
                  FROM dbo.PropertyDetails WHERE PropertyId=@PropertyId",
                reader => new GalePropertySnapshot(
                    NullableString(reader, 0), NullableString(reader, 1), NullableString(reader, 2),
                    NullableString(reader, 3), NullableString(reader, 4),
                    NullableString(reader, 5),
                    reader.IsDBNull(6) ? null : reader.GetBoolean(6), NullableString(reader, 7),
                    NullableString(reader, 8), NullableString(reader, 9),
                    NullableString(reader, 10), NullableString(reader, 11),
                    NullableString(reader, 12),
                    reader.IsDBNull(13) ? null : reader.GetDecimal(13)),
                command => command.Parameters.Add("@PropertyId", SqlDbType.Int).Value = propertyId!.Value,
                connection, transaction, cancellationToken);
            if (snapshots.Count != 1)
                throw new ReceiptValidationException("gale_property_missing",
                    "The selected Gale property could not be verified.");
            galeSnapshot = snapshots[0];
            if (galeSnapshot.GstRegistered == true && !IsValidGstin(galeSnapshot.Gstin))
                throw new ReceiptValidationException("gale_gstin_invalid",
                    "The linked Gale property has an invalid GSTIN. Correct the master record before creating this receipt.");
        }
        var fy = ReceiptPricing.FinancialYear(DateTime.Now).Label;
        var nextMarketNumber = await db.ScalarAsync<int>(
            @"SELECT COALESCE(MAX(MarketLastNumber),0)+1
              FROM dbo.New_Receipts WITH (TABLOCKX,HOLDLOCK)
              WHERE MarketId=@Market AND FinancialYear=@FY",
            command =>
            {
                command.Parameters.Add("@Market", SqlDbType.Int).Value = request.MarketId;
                command.Parameters.Add("@FY", SqlDbType.VarChar, 7).Value = fy;
            }, connection, transaction, cancellationToken) ?? 1;
        // ReceiptNumber is globally unique; MarketLastNumber remains per market.
        var nextReceiptNumber = await db.ScalarAsync<int>(
            @"SELECT COALESCE(MAX(TRY_CONVERT(int,SUBSTRING(ReceiptNumber,LEN(@FY)+2,20))),0)+1
              FROM dbo.New_Receipts WITH (TABLOCKX,HOLDLOCK)
              WHERE ReceiptNumber LIKE @FY + '-%'",
            command => command.Parameters.Add("@FY", SqlDbType.VarChar, 7).Value = fy,
            connection, transaction, cancellationToken) ?? 1;
        var receiptNumber = fy + "-" + nextReceiptNumber.ToString("0000", CultureInfo.InvariantCulture);

        long? permitId = null;
        if (isPheri)
        {
            var start = request.LicenseValidFrom!.Value.ToDateTime(TimeOnly.MinValue);
            var validTo = ReceiptPricing.FinancialYear(start).End;
            permitId = await db.ScalarAsync<long>(
                @"INSERT INTO dbo.FeriParvanaPermits
                      (PermitNumber,CustomerId,MarketId,BusinessType,LicenseValidFrom,LicenseValidTo,PermitDate,Status)
                      OUTPUT INSERTED.PermitId
                      VALUES(@Number,@Customer,@Market,@Business,@From,@To,CAST(SYSUTCDATETIME() AS DATE),'Active')",
                command =>
                {
                    command.Parameters.Add("@Number", SqlDbType.VarChar, 50).Value =
                        "PP-" + Guid.NewGuid().ToString("N").ToUpperInvariant();
                    command.Parameters.Add("@Customer", SqlDbType.Int).Value = customerId;
                    command.Parameters.Add("@Market", SqlDbType.Int).Value = request.MarketId;
                    command.Parameters.Add("@Business", SqlDbType.NVarChar, 150).Value = request.BusinessType!.Trim();
                    command.Parameters.Add("@From", SqlDbType.Date).Value = start.Date;
                    command.Parameters.Add("@To", SqlDbType.Date).Value = validTo.Date;
                }, connection, transaction, cancellationToken);
        }

        var receiptId = await db.ScalarAsync<long>(
            @"INSERT INTO dbo.New_Receipts
                  (ReceiptNumber,MarketId,ReceiptTypeId,CustomerId,PropertyId,EmployeeUserId,IssueDate,FinancialYear,
                   BaseAmount,BaseAmountOverrideReason,CGSTAmount,SGSTAmount,ParvanaFeeAmount,TotalAmount,
                   AmountInWords,PaymentMode,Status,FeriParvanaPermitId,AccountHeadId,ApplicantAddress,PethId,ZoneId,
                   PTNNumber,PreviousAmountPaid,PreviousPendingAmount,CurrentAmount,TotalPayableAmount,
                   AmountReceived,RemainingPendingAmount,PethNameSnapshot,Particulars,DetailAmount,MarketLastNumber,
                   GaleNoSnapshot,GaleLocationSnapshot,GaleOwnerSnapshot,OwnerAddressSnapshot,
                   OwnerMobileNumberSnapshot,OwnerPermanentLocationSnapshot,GSTRegisteredSnapshot,GSTINSnapshot,RentTypeSnapshot,RentAmountSnapshot,
                   BankAccountNumberSnapshot,AccountHolderNameSnapshot,IFSCCodeSnapshot,BranchSnapshot,
                   IdempotencyKey)
                  OUTPUT INSERTED.ReceiptId
                  VALUES(@Number,@Market,@Type,@Customer,@Property,@User,SYSUTCDATETIME(),@FY,
                   @Base,@OverrideReason,@CGST,@SGST,@Fee,@Total,@Words,@PaymentMode,'Paid',@Permit,@AccountHead,@Address,@Peth,@Zone,
                   @PTN,@PreviousPaid,@Previous,@Current,@TotalPayable,@Received,@Remaining,@PethName,@Particulars,@DetailAmount,@MarketNumber,
                   @GaleNo,@GaleLocation,@GaleOwner,@OwnerAddress,@OwnerMobile,@OwnerPermanentLocation,@GstRegistered,@Gstin,@RentType,@RentAmount,
                   @BankAccountNumber,@AccountHolderName,@IfscCode,@Branch,
                   @IdempotencyKey)",
            command =>
            {
                command.Parameters.Add("@Number", SqlDbType.VarChar, 30).Value = receiptNumber;
                command.Parameters.Add("@Market", SqlDbType.Int).Value = request.MarketId;
                command.Parameters.Add("@Type", SqlDbType.Int).Value = request.ReceiptTypeId;
                command.Parameters.Add("@Customer", SqlDbType.Int).Value = customerId;
                command.Parameters.Add("@Property", SqlDbType.Int).Value = propertyId!.Value;
                command.Parameters.Add("@User", SqlDbType.Int).Value = userId;
                command.Parameters.Add("@FY", SqlDbType.VarChar, 7).Value = fy;
                AddDecimal(command, "@Base", price.BaseAmount);
                command.Parameters.Add("@OverrideReason", SqlDbType.NVarChar, 300).Value =
                    (object?)baseAmountOverrideReason ?? DBNull.Value;
                AddDecimal(command, "@CGST", price.CgstAmount);
                AddDecimal(command, "@SGST", price.SgstAmount);
                AddDecimal(command, "@Fee", price.ParvanaFeeAmount);
                AddDecimal(command, "@Total", totalPayable);
                command.Parameters.Add("@Words", SqlDbType.NVarChar, 300).Value = AmountInWords(totalPayable);
                command.Parameters.Add("@PaymentMode", SqlDbType.VarChar, 20).Value = paymentMode;
                command.Parameters.Add("@Permit", SqlDbType.BigInt).Value = (object?)permitId ?? DBNull.Value;
                command.Parameters.Add("@AccountHead", SqlDbType.Int).Value =
                    isPheri ? (object?)accountHeadId ?? DBNull.Value : DBNull.Value;
                command.Parameters.Add("@Address", SqlDbType.NVarChar, 500).Value =
                    isPheri ? request.ApplicantAddress!.Trim() : DBNull.Value;
                command.Parameters.Add("@Peth", SqlDbType.Int).Value = pethId;
                command.Parameters.Add("@Zone", SqlDbType.Int).Value = (object?)request.ZoneId ?? DBNull.Value;
                command.Parameters.Add("@PTN", SqlDbType.NVarChar, 60).Value =
                    string.IsNullOrWhiteSpace(request.PtnNumber) ? DBNull.Value : request.PtnNumber.Trim();
                AddDecimal(command, "@PreviousPaid", previous.PreviousAmountPaid);
                AddDecimal(command, "@Previous", previous.PreviousOutstandingBalance);
                AddDecimal(command, "@Current", price.TotalAmount);
                AddDecimal(command, "@TotalPayable", totalPayable);
                AddDecimal(command, "@Received", amountReceived);
                AddDecimal(command, "@Remaining", totalPayable - amountReceived);
                command.Parameters.Add("@PethName", SqlDbType.NVarChar, 300).Value =
                    pethNames.Count == 0 ? DBNull.Value : $"{pethNames[0].NameMr} ({pethNames[0].NameEn})";
                command.Parameters.Add("@Particulars", SqlDbType.NVarChar, 600).Value =
                    string.IsNullOrWhiteSpace(request.Particulars) ? DBNull.Value : request.Particulars.Trim();
                command.Parameters.Add("@DetailAmount", SqlDbType.Decimal).Value =
                    isPheri ? price.BaseAmount : DBNull.Value;
                command.Parameters["@DetailAmount"].Precision = 18;
                command.Parameters["@DetailAmount"].Scale = 2;
                command.Parameters.Add("@MarketNumber", SqlDbType.Int).Value = nextMarketNumber;
                command.Parameters.Add("@GaleNo", SqlDbType.NVarChar, 100).Value =
                    (object?)galeSnapshot?.GaleNo ?? DBNull.Value;
                command.Parameters.Add("@GaleLocation", SqlDbType.NVarChar, 400).Value =
                    (object?)galeSnapshot?.GaleLocation ?? DBNull.Value;
                command.Parameters.Add("@GaleOwner", SqlDbType.NVarChar, 300).Value =
                    (object?)galeSnapshot?.GaleOwner ?? DBNull.Value;
                command.Parameters.Add("@OwnerAddress", SqlDbType.NVarChar, 1000).Value =
                    (object?)galeSnapshot?.OwnerAddress ?? DBNull.Value;
                command.Parameters.Add("@OwnerMobile", SqlDbType.VarChar, 10).Value =
                    (object?)galeSnapshot?.OwnerMobileNumber ?? DBNull.Value;
                command.Parameters.Add("@OwnerPermanentLocation", SqlDbType.NVarChar, 500).Value =
                    (object?)galeSnapshot?.OwnerPermanentLocation ?? DBNull.Value;
                command.Parameters.Add("@GstRegistered", SqlDbType.Bit).Value =
                    (object?)galeSnapshot?.GstRegistered ?? DBNull.Value;
                command.Parameters.Add("@Gstin", SqlDbType.VarChar, 15).Value =
                    (object?)galeSnapshot?.Gstin ?? DBNull.Value;
                command.Parameters.Add("@RentType", SqlDbType.VarChar, 10).Value =
                    (object?)galeSnapshot?.RentType ?? DBNull.Value;
                var rentAmount = command.Parameters.Add("@RentAmount", SqlDbType.Decimal);
                rentAmount.Precision = 12;
                rentAmount.Scale = 2;
                rentAmount.Value = (object?)galeSnapshot?.RentAmount ?? DBNull.Value;
                command.Parameters.Add("@BankAccountNumber", SqlDbType.VarChar, 18).Value =
                    (object?)galeSnapshot?.BankAccountNumber ?? DBNull.Value;
                command.Parameters.Add("@AccountHolderName", SqlDbType.NVarChar, 150).Value =
                    (object?)galeSnapshot?.AccountHolderName ?? DBNull.Value;
                command.Parameters.Add("@IfscCode", SqlDbType.VarChar, 11).Value =
                    (object?)galeSnapshot?.IfscCode ?? DBNull.Value;
                command.Parameters.Add("@Branch", SqlDbType.NVarChar, 150).Value =
                    (object?)galeSnapshot?.Branch ?? DBNull.Value;
                command.Parameters.Add("@IdempotencyKey", SqlDbType.VarChar, 64).Value =
                    (object?)receiptIdempotencyKey ?? DBNull.Value;
            }, connection, transaction, cancellationToken);

        var paymentSnapshot = JsonSerializer.Serialize(new
        {
            customerId,
            propertyId,
            ptnNumber = request.PtnNumber,
            receiptNumber,
            totalPayableAmount = totalPayable,
            amountReceived,
            remainingOutstandingAmount = totalPayable - amountReceived,
            paymentMode,
            financialYear = fy,
            createdBy = userId
        });
        await db.ExecuteAsync(
            @"INSERT INTO dbo.Payment
                  (RecordType,CustomerId,PropertyId,Amount,Status,PaymentMode,Gateway,GatewayOrderId,
                   GatewayResponseJson,ConfirmedAt,PaymentDate,CreatedBy,TransactionId,GatewayPaymentId,
                   TransactionReference,ReceiptDataJson,CompletedAt,FinancialYear)
              VALUES('PaymentTransaction',@Customer,@Property,@Amount,'Success',@PaymentMode,@Gateway,
                   @OrderId,@Response,SYSUTCDATETIME(),SYSUTCDATETIME(),@UserId,@TransactionId,
                   @GatewayPaymentId,@ReceiptNumber,@ReceiptData,SYSUTCDATETIME(),@FY)",
            command =>
            {
                command.Parameters.Add("@Customer", SqlDbType.Int).Value = customerId;
                command.Parameters.Add("@Property", SqlDbType.Int).Value = propertyId!.Value;
                AddDecimal(command, "@Amount", amountReceived);
                command.Parameters.Add("@PaymentMode", SqlDbType.VarChar, 20).Value = paymentMode;
                command.Parameters.Add("@Gateway", SqlDbType.VarChar, 30).Value =
                    paymentMode == "Razorpay" ? (object)"RAZORPAY" : DBNull.Value;
                command.Parameters.Add("@OrderId", SqlDbType.VarChar, 100).Value =
                    paymentOrderId is null ? DBNull.Value : paymentOrderId;
                command.Parameters.Add("@Response", SqlDbType.NVarChar, -1).Value =
                    (object?)gatewayResponseJson ?? DBNull.Value;
                command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                command.Parameters.Add("@TransactionId", SqlDbType.VarChar, 100).Value =
                    (object?)paymentId ?? DBNull.Value;
                command.Parameters.Add("@GatewayPaymentId", SqlDbType.VarChar, 100).Value =
                    (object?)paymentId ?? DBNull.Value;
                command.Parameters.Add("@ReceiptNumber", SqlDbType.NVarChar, 240).Value = receiptNumber;
                command.Parameters.Add("@ReceiptData", SqlDbType.NVarChar, -1).Value = paymentSnapshot;
                command.Parameters.Add("@FY", SqlDbType.VarChar, 7).Value = fy;
            }, connection, transaction, cancellationToken);

        await WriteAuditAsync(connection, transaction, receiptId!.Value, receiptNumber, paymentMode,
            cancellationToken);
        return new ReceiptCreatedDto(receiptId.Value, receiptNumber, fy, price.BaseAmount,
            price.CgstAmount, price.SgstAmount, price.ParvanaFeeAmount, totalPayable, "Paid", paymentMode)
        {
            AmountReceived = amountReceived,
            RemainingPendingAmount = totalPayable - amountReceived
        };
    }

    private async Task WriteAuditAsync(SqlConnection connection, SqlTransaction transaction,
        long receiptId, string receiptNumber, string paymentMode, CancellationToken cancellationToken)
    {
        await db.ExecuteAsync(
            @"INSERT INTO dbo.AuditLogs(UserId,EmployeeId,UserNameSnapshot,UserRoleSnapshot,ModuleName,
              PageName,Action,EntityType,EntityId,Description,Success,IPAddress,DeviceInfo)
              SELECT @UserId,u.EmployeeSerialNo,u.FullName,r.RoleName,N'Receipts',N'API',
                     'CREATE','Receipt',@EntityId,@Description,1,@Ip,@Device
              FROM dbo.Users u INNER JOIN dbo.Roles r ON r.RoleId=u.RoleId WHERE u.UserId=@UserId",
            command =>
            {
                command.Parameters.Add("@UserId", SqlDbType.Int).Value = AccessService.UserId(User);
                command.Parameters.Add("@EntityId", SqlDbType.VarChar, 50).Value = receiptId.ToString(CultureInfo.InvariantCulture);
                command.Parameters.Add("@Description", SqlDbType.NVarChar, 1000).Value =
                    $"{paymentMode} receipt created through the API.";
                command.Parameters.Add("@Ip", SqlDbType.VarChar, 45).Value =
                    (object?)HttpContext.Connection.RemoteIpAddress?.ToString() ?? DBNull.Value;
                command.Parameters.Add("@Device", SqlDbType.NVarChar, 500).Value =
                    (object?)Request.Headers.UserAgent.ToString() ?? DBNull.Value;
            }, connection, transaction, cancellationToken);
    }

    private static bool IsValidGstin(string? value) =>
        string.IsNullOrWhiteSpace(value) ||
        System.Text.RegularExpressions.Regex.IsMatch(
            value.Trim().ToUpperInvariant(),
            @"^[0-9]{2}[A-Z]{5}[0-9]{4}[A-Z][1-9A-Z]Z[0-9A-Z]$");

    private static bool IsValidIfsc(string? value) =>
        string.IsNullOrWhiteSpace(value) ||
        System.Text.RegularExpressions.Regex.IsMatch(
            value.Trim().ToUpperInvariant(), @"^[A-Z]{4}0[A-Z0-9]{6}$");

    private static bool IsValidBankAccount(string? value) =>
        string.IsNullOrWhiteSpace(value) ||
        (value.Trim().Length is >= 6 and <= 18 &&
         value.Trim().All(char.IsDigit));

    private sealed record GalePropertySnapshot(
        string? GaleNo,
        string? GaleLocation,
        string? GaleOwner,
        string? OwnerAddress,
        string? OwnerMobileNumber,
        string? OwnerPermanentLocation,
        bool? GstRegistered,
        string? Gstin,
        string? BankAccountNumber,
        string? AccountHolderName,
        string? IfscCode,
        string? Branch,
        string? RentType,
        decimal? RentAmount);

    private async Task WriteAuditEventAsync(SqlConnection connection, SqlTransaction transaction,
        long receiptId, string action, string description, CancellationToken cancellationToken)
    {
        await db.ExecuteAsync(
            @"INSERT INTO dbo.AuditLogs(UserId,EmployeeId,UserNameSnapshot,UserRoleSnapshot,ModuleName,
              PageName,Action,EntityType,EntityId,Description,Success,IPAddress,DeviceInfo)
              SELECT @UserId,u.EmployeeSerialNo,u.FullName,r.RoleName,N'Receipts',N'API',
                     @Action,'Receipt',@EntityId,@Description,1,@Ip,@Device
              FROM dbo.Users u INNER JOIN dbo.Roles r ON r.RoleId=u.RoleId WHERE u.UserId=@UserId",
            command =>
            {
                command.Parameters.Add("@UserId", SqlDbType.Int).Value = AccessService.UserId(User);
                command.Parameters.Add("@EntityId", SqlDbType.VarChar, 50).Value = receiptId.ToString(CultureInfo.InvariantCulture);
                command.Parameters.Add("@Action", SqlDbType.VarChar, 50).Value = action;
                command.Parameters.Add("@Description", SqlDbType.NVarChar, 1000).Value = description;
                command.Parameters.Add("@Ip", SqlDbType.VarChar, 45).Value =
                    (object?)HttpContext.Connection.RemoteIpAddress?.ToString() ?? DBNull.Value;
                command.Parameters.Add("@Device", SqlDbType.NVarChar, 500).Value =
                    (object?)Request.Headers.UserAgent.ToString() ?? DBNull.Value;
            }, connection, transaction, cancellationToken);
    }

    private async Task<bool> CanAccessReceiptAsync(long id, CancellationToken cancellationToken)
    {
        var userId = AccessService.UserId(User);
        var scope = ReceiptScope("r", AccessService.Role(User),
            await access.IsPheriAuthorizedAsync(userId, cancellationToken));
        var types = await db.QueryAsync<string>(
            @"SELECT rt.TypeName FROM dbo.New_Receipts r
              INNER JOIN dbo.ReceiptTypes rt ON rt.ReceiptTypeId=r.ReceiptTypeId
              WHERE r.ReceiptId=@Id AND r.IsDeleted=0 " + scope.Sql,
            reader => reader.GetString(0),
            command =>
            {
                command.Parameters.Add("@Id", SqlDbType.BigInt).Value = id;
                BindScope(command, scope, userId);
            },
            cancellationToken: cancellationToken);
        return types.Count == 1 &&
            await access.CanViewTypeAsync(User, types[0], cancellationToken);
    }

    private async Task<string> CreateDownloadTokenAsync(long receiptId, int expiryDays,
        CancellationToken cancellationToken)
    {
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var tokenHash = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        await db.ExecuteAsync(
            @"UPDATE dbo.New_Receipts
              SET TokenHash=@TokenHash,
                  TokenExpiresAt=DATEADD(DAY,@ExpiryDays,SYSUTCDATETIME()),
                  TokenCreatedAt=SYSUTCDATETIME(),LastDownloadedAt=NULL
              WHERE ReceiptId=@ReceiptId AND Status='Paid' AND IsDeleted=0",
            command =>
            {
                command.Parameters.Add("@TokenHash", SqlDbType.VarBinary, 32).Value = tokenHash;
                command.Parameters.Add("@ReceiptId", SqlDbType.BigInt).Value = receiptId;
                command.Parameters.Add("@ExpiryDays", SqlDbType.Int).Value = expiryDays;
            }, cancellationToken: cancellationToken);
        return token;
    }

    private async Task<IActionResult> ProxyLegacyPdfAsync(long receiptId, string token,
        CancellationToken cancellationToken)
    {
        var legacyBaseUri = GetPublicBaseUri(configuration["LegacyReceipts:PublicBaseUrl"]);
        if (legacyBaseUri is null || legacyBaseUri.Scheme != Uri.UriSchemeHttps)
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new ApiError("receipt_pdf_unavailable", "The legacy receipt PDF service is not configured."));
        var pdfUri = new Uri(legacyBaseUri,
            "ReceiptPdf.aspx?token=" + Uri.EscapeDataString(token));
        try
        {
            using var response = await clients.CreateClient(nameof(ApiController))
                .GetAsync(pdfUri, cancellationToken);
            if (!response.IsSuccessStatusCode)
                return StatusCode(StatusCodes.Status502BadGateway,
                    new ApiError("receipt_pdf_unavailable", "The legacy receipt PDF service could not return the receipt."));
            var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
            if (bytes.Length < 4 || bytes[0] != (byte)'%' ||
                bytes[1] != (byte)'P' || bytes[2] != (byte)'D' || bytes[3] != (byte)'F')
                return StatusCode(StatusCodes.Status502BadGateway,
                    new ApiError("receipt_pdf_invalid", "The legacy receipt PDF response was invalid."));
            return File(bytes, "application/pdf", $"receipt-{receiptId}.pdf");
        }
        catch (HttpRequestException)
        {
            return StatusCode(StatusCodes.Status502BadGateway,
                new ApiError("receipt_pdf_unavailable", "The legacy receipt PDF service could not be reached."));
        }
    }

    private async Task<long> CreateResendNotificationAsync(long receiptId, string mobileNumber,
        CancellationToken cancellationToken)
    {
        return await db.ScalarAsync<long>(
            @"UPDATE dbo.New_Receipts
              SET NotificationId=COALESCE(NotificationId,0)+1,
                  NotificationType='Resend',MobileNumber=@MobileNumber,
                  SmsStatus='Sending',ProviderResponse=NULL,
                  SmsCreatedAt=SYSUTCDATETIME(),SmsSentAt=NULL
              OUTPUT INSERTED.NotificationId
              WHERE ReceiptId=@ReceiptId AND Status='Paid' AND IsDeleted=0",
            command =>
            {
                command.Parameters.Add("@ReceiptId", SqlDbType.BigInt).Value = receiptId;
                command.Parameters.Add("@MobileNumber", SqlDbType.VarChar, 10).Value = mobileNumber;
            }, cancellationToken: cancellationToken) ??
            throw new InvalidOperationException("The SMS notification could not be recorded.");
    }

    private Task<int> CompleteSmsNotificationAsync(long notificationId, bool sent,
        string providerResponse, CancellationToken cancellationToken) =>
        db.ExecuteAsync(
            @"UPDATE dbo.New_Receipts
              SET SmsStatus=@Status,ProviderResponse=@Response,
                  SmsSentAt=CASE WHEN @Sent=1 THEN SYSUTCDATETIME() ELSE NULL END
              WHERE NotificationId=@Id AND SmsStatus='Sending'",
            command =>
            {
                command.Parameters.Add("@Status", SqlDbType.VarChar, 20).Value =
                    sent ? "Sent" : "Failed";
                command.Parameters.Add("@Response", SqlDbType.NVarChar, 1000).Value =
                    providerResponse;
                command.Parameters.Add("@Sent", SqlDbType.Bit).Value = sent;
                command.Parameters.Add("@Id", SqlDbType.BigInt).Value = notificationId;
            }, cancellationToken: cancellationToken);

    private static Uri? GetPublicBaseUri(string? configuredValue)
    {
        if (!Uri.TryCreate(configuredValue, UriKind.Absolute, out var baseUri) ||
            !baseUri.IsAbsoluteUri || baseUri.Query.Length > 0 || baseUri.Fragment.Length > 0)
            return null;
        return baseUri.AbsoluteUri.EndsWith("/", StringComparison.Ordinal)
            ? baseUri
            : new Uri(baseUri.AbsoluteUri + "/", UriKind.Absolute);
    }

    private static bool TryGetDownloadExpiryDays(string? configuredValue, out int expiryDays) =>
        int.TryParse(configuredValue, out expiryDays) && expiryDays is >= 1 and <= 3650;

    private static string Limit(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];

    private static string AmountInWords(decimal amount)
    {
        var rupees = decimal.ToInt64(decimal.Truncate(amount));
        var paise = decimal.ToInt32((amount - rupees) * 100m);
        var result = NumberWords(rupees) + " Rupees";
        if (paise > 0) result += " and " + NumberWords(paise) + " Paise";
        return (result + " Only").Length <= 300 ? result + " Only" : amount.ToString("0.00", CultureInfo.InvariantCulture);
    }

    private static string NumberWords(long number)
    {
        if (number == 0) return "Zero";
        var ones = new[] { "", "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine",
            "Ten", "Eleven", "Twelve", "Thirteen", "Fourteen", "Fifteen", "Sixteen", "Seventeen",
            "Eighteen", "Nineteen" };
        var tens = new[] { "", "", "Twenty", "Thirty", "Forty", "Fifty", "Sixty", "Seventy", "Eighty", "Ninety" };
        string UnderThousand(int n)
        {
            var parts = new List<string>();
            if (n >= 100) { parts.Add(ones[n / 100]); parts.Add("Hundred"); n %= 100; }
            if (n >= 20) { parts.Add(tens[n / 10]); n %= 10; }
            if (n > 0) parts.Add(ones[n]);
            return string.Join(" ", parts);
        }
        var chunks = new List<string>();
        foreach (var unit in new[] { (1_000_000_000L, "Billion"), (1_000_000L, "Million"),
                     (1_000L, "Thousand"), (1L, "") })
        {
            var part = (int)(number / unit.Item1);
            if (part > 0)
            {
                chunks.Add(UnderThousand(part));
                if (unit.Item2.Length > 0) chunks.Add(unit.Item2);
                number %= unit.Item1;
            }
        }
        return string.Join(" ", chunks);
    }

    private static void AddDecimal(SqlCommand command, string name, decimal value)
    {
        var parameter = command.Parameters.Add(name, SqlDbType.Decimal);
        parameter.Precision = 12;
        parameter.Scale = 2;
        parameter.Value = value;
    }

    private (string Sql, bool PheriVisible) ReceiptScope(string alias, string role, bool pheriVisible)
    {
        var filters = new List<string>();
        if (role is not ("Admin" or "SuperAdmin"))
        {
            filters.Add($@"NOT EXISTS (
                SELECT 1 FROM dbo.Users su
                INNER JOIN dbo.Roles sr ON sr.RoleId=su.RoleId
                WHERE su.UserId={alias}.EmployeeUserId AND sr.RoleName='SuperAdmin')");
        }
        if (!pheriVisible)
            filters.Add("LOWER(LTRIM(RTRIM(rt.TypeName))) IN ('ota','gale')");
        if (role == "Market Officer")
            filters.Add($@"{alias}.MarketId IN (SELECT MarketId FROM dbo.EmployeeMarketAssignment
                WHERE UserId=@ScopeUserId AND IsActive=1
                  AND (AssignedTo IS NULL OR AssignedTo>=CAST(SYSUTCDATETIME() AS DATE)))");
        if (role == "Employee")
            filters.Add($"{alias}.EmployeeUserId=@ScopeUserId");
        return (filters.Count == 0 ? "" : " AND " + string.Join(" AND ", filters), pheriVisible);
    }

    private static (string Sql, bool PheriVisible) ReportReceiptScope(
        string alias,
        string role,
        bool receiptsVisible,
        bool pheriVisible,
        bool marketScoped)
    {
        var filters = new List<string>();
        if (marketScoped)
        {
            filters.Add($@"NOT EXISTS (
                SELECT 1 FROM dbo.Users su
                INNER JOIN dbo.Roles sr ON sr.RoleId=su.RoleId
                WHERE su.UserId={alias}.EmployeeUserId AND sr.RoleName='SuperAdmin')");
            filters.Add($@"{alias}.MarketId IN (
                SELECT MarketId FROM dbo.EmployeeMarketAssignment
                WHERE UserId=@ScopeUserId AND IsActive=1
                  AND AssignedFrom<=CAST(SYSUTCDATETIME() AS DATE)
                  AND (AssignedTo IS NULL OR AssignedTo>=CAST(SYSUTCDATETIME() AS DATE)))");
            if (role == "Employee")
                filters.Add($"{alias}.EmployeeUserId=@ScopeUserId");
        }
        var visibleTypes = new List<string>();
        if (receiptsVisible)
            visibleTypes.Add("'ota','gale','khulijaga','hawker'");
        if (pheriVisible)
            visibleTypes.Add("'receipt','pheri parvana','feri parvana'");
        filters.Add(visibleTypes.Count == 0
            ? "1=0"
            : "LOWER(LTRIM(RTRIM(rt.TypeName))) IN (" + string.Join(",", visibleTypes) + ")");
        return (filters.Count == 0 ? "" : " AND " + string.Join(" AND ", filters), pheriVisible);
    }

    private static void BindScope(SqlCommand command, (string Sql, bool PheriVisible) scope, int userId)
    {
        if (scope.Sql.Contains("@ScopeUserId", StringComparison.Ordinal))
            command.Parameters.Add("@ScopeUserId", SqlDbType.Int).Value = userId;
    }

    private static bool ValidPage(ref int page, ref int pageSize, out IActionResult? error)
    {
        error = null;
        if (page < 1 || pageSize < 1 || pageSize > 100)
        {
            error = new BadRequestObjectResult(new ApiError("invalid_paging", "page must be positive and pageSize must be between 1 and 100."));
            return false;
        }
        return true;
    }

    private static bool ValidDateRange(DateOnly? from, DateOnly? to) =>
        !from.HasValue || !to.HasValue || from.Value <= to.Value;

    private async Task<ApiError?> ValidatePethAndZoneAsync(
        int? pethId,
        int? zoneId,
        CancellationToken cancellationToken)
    {
        if (!pethId.HasValue)
            return new ApiError("peth_required", "Select an active Peth.");
        var activePeth = await db.ScalarAsync<int>(
            "SELECT COUNT(*) FROM dbo.PethMaster WHERE PethId=@Id AND IsActive=1",
            command => command.Parameters.Add("@Id", SqlDbType.Int).Value = pethId.Value,
            cancellationToken: cancellationToken);
        if (activePeth != 1)
            return new ApiError("peth_inactive", "Select an active Peth.");
        if (zoneId.HasValue)
        {
            var activeZone = await db.ScalarAsync<int>(
                "SELECT COUNT(*) FROM dbo.ZoneMaster WHERE ZoneId=@Id AND IsActive=1",
                command => command.Parameters.Add("@Id", SqlDbType.Int).Value = zoneId.Value,
                cancellationToken: cancellationToken);
            if (activeZone != 1)
                return new ApiError("zone_inactive", "Select an active Zone or leave it blank.");
        }
        return null;
    }

    private static ReceiptQuoteDto WithFinancialSummary(
        ReceiptQuoteDto quote,
        ReceiptFinancialSummaryDto previous)
    {
        var currentAmount = quote.TotalAmount;
        return quote with
        {
            PreviousAmount = previous.PreviousAmount,
            PreviousAmountPaid = previous.PreviousAmountPaid,
            PreviousOutstandingBalance = previous.PreviousOutstandingBalance,
            CurrentAmount = currentAmount,
            TotalPayableAmount = currentAmount.HasValue
                ? currentAmount.Value + previous.PreviousOutstandingBalance
                : null
        };
    }

    private static string? NullableString(SqlDataReader reader, int ordinal) =>
        reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);

    private sealed class ReceiptValidationException(string code, string message) : Exception(message)
    {
        public string Code { get; } = code;
    }
}
