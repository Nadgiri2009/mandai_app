using System.Data;
using Mandai.Api.Models;
using Microsoft.Data.SqlClient;

namespace Mandai.Api.Services;

public sealed class ReceiptFinancialSummaryService(SqlDatabase db)
{
    public async Task<ReceiptFinancialSummaryDto> GetForDraftAsync(
        int marketId,
        string? propertyNumber,
        string? ptnNumber,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(propertyNumber))
            return await GetForPtnAsync(marketId, ptnNumber, cancellationToken);

        var matches = await db.QueryAsync<(int CustomerId, int PropertyId)>(
            @"SELECT TOP (2) p.CustomerId,p.PropertyId
              FROM dbo.PropertyDetails p
              WHERE p.CustomerId IS NOT NULL
                AND p.MarketId=@MarketId AND p.OtaGaleNo=@Property
              ORDER BY p.PropertyId",
            reader => (reader.GetInt32(0), reader.GetInt32(1)),
            command =>
            {
                command.Parameters.Add("@MarketId", SqlDbType.Int).Value = marketId;
                command.Parameters.Add("@Property", SqlDbType.VarChar, 30).Value = propertyNumber.Trim();
            },
            cancellationToken: cancellationToken);

        if (matches.Count == 1)
            return await GetForPropertyAsync(matches[0].CustomerId, matches[0].PropertyId,
                cancellationToken);
        return matches.Count == 0
            ? await GetForPtnAsync(marketId, ptnNumber, cancellationToken)
            : Empty();
    }

    public async Task<ReceiptFinancialSummaryDto> GetForPropertyAsync(
        int customerId,
        int propertyId,
        CancellationToken cancellationToken,
        SqlConnection? connection = null,
        SqlTransaction? transaction = null) =>
        await GetAsync(customerId, propertyId, null, null, false, cancellationToken,
            connection, transaction);

    public async Task<ReceiptFinancialSummaryDto> GetForPtnAsync(
        int marketId,
        string? ptnNumber,
        CancellationToken cancellationToken,
        SqlConnection? connection = null,
        SqlTransaction? transaction = null) =>
        string.IsNullOrWhiteSpace(ptnNumber)
            ? Empty()
            : await GetAsync(null, null, marketId, ptnNumber.Trim(), true,
                cancellationToken, connection, transaction);

    private async Task<ReceiptFinancialSummaryDto> GetAsync(
        int? customerId,
        int? propertyId,
        int? marketId,
        string? ptnNumber,
        bool matchByPtn,
        CancellationToken cancellationToken,
        SqlConnection? connection,
        SqlTransaction? transaction)
    {
        var rows = await db.QueryAsync<ReceiptFinancialSummaryDto>(
            @";WITH PriorReceipts AS
              (
                  SELECT r.ReceiptId,r.TotalAmount,r.Status,r.CurrentAmount,r.AmountReceived,
                         transactionPayments.Amount AS TransactionPaymentAmount,
                         gatewayPayments.Amount AS GatewayPaymentAmount
                  FROM dbo.New_Receipts r
                  OUTER APPLY
                  (
                      SELECT SUM(CASE WHEN pt.Status='Reversal' THEN -pt.Amount ELSE pt.Amount END) AS Amount
                      FROM dbo.Payment pt
                      WHERE pt.RecordType='PaymentTransaction'
                        AND pt.TransactionReference=r.ReceiptNumber
                        AND pt.Status IN ('Success','Reversal')
                  ) transactionPayments
                  OUTER APPLY
                  (
                      SELECT SUM(p.Amount) AS Amount
                      FROM dbo.Payment p
                      WHERE p.RecordType='Payment' AND p.TransactionReference=r.ReceiptNumber
                        AND p.Status='Success'
                  ) gatewayPayments
                  WHERE r.MarketId=COALESCE(@MarketId,r.MarketId)
                    AND ((@MatchByPtn=0 AND r.CustomerId=@CustomerId AND r.PropertyId=@PropertyId)
                         OR (@MatchByPtn=1 AND @PTNNumber IS NOT NULL AND r.PTNNumber=@PTNNumber))
                    AND r.Status IN ('Paid','Pending')
                    AND r.IsDeleted=0 AND r.DeletedAt IS NULL
              ),
              Totals AS
              (
                  SELECT COALESCE(SUM(COALESCE(CurrentAmount,TotalAmount)),0) AS PreviousAmount,
                         COALESCE(SUM(CASE WHEN NULLIF(AmountReceived,0) IS NOT NULL THEN AmountReceived
                                           WHEN TransactionPaymentAmount IS NOT NULL THEN TransactionPaymentAmount
                                           WHEN GatewayPaymentAmount IS NOT NULL THEN GatewayPaymentAmount
                                           WHEN Status='Paid' THEN TotalAmount ELSE 0 END),0) AS PreviousAmountPaid
                  FROM PriorReceipts
              )
              SELECT PreviousAmount,PreviousAmountPaid,
                     CASE WHEN PreviousAmount>PreviousAmountPaid
                          THEN PreviousAmount-PreviousAmountPaid ELSE 0 END AS PreviousOutstandingBalance,
                     CAST(0 AS DECIMAL(18,2)) AS CurrentAmount,
                     CASE WHEN PreviousAmount>PreviousAmountPaid
                          THEN PreviousAmount-PreviousAmountPaid ELSE 0 END AS TotalPayableAmount
              FROM Totals",
            reader => new ReceiptFinancialSummaryDto(
                reader.GetDecimal(0), reader.GetDecimal(1), reader.GetDecimal(2),
                reader.GetDecimal(3), reader.GetDecimal(4)),
            command =>
            {
                command.Parameters.Add("@CustomerId", SqlDbType.Int).Value =
                    (object?)customerId ?? DBNull.Value;
                command.Parameters.Add("@PropertyId", SqlDbType.Int).Value =
                    (object?)propertyId ?? DBNull.Value;
                command.Parameters.Add("@MarketId", SqlDbType.Int).Value =
                    (object?)marketId ?? DBNull.Value;
                command.Parameters.Add("@PTNNumber", SqlDbType.NVarChar, 60).Value =
                    (object?)ptnNumber ?? DBNull.Value;
                command.Parameters.Add("@MatchByPtn", SqlDbType.Bit).Value = matchByPtn;
            },
            connection,
            transaction,
            cancellationToken);
        return rows.Count == 0 ? Empty() : rows[0];
    }

    public static ReceiptFinancialSummaryDto Empty() => new(0m, 0m, 0m, 0m, 0m);
}
