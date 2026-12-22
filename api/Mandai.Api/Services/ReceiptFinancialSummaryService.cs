using System.Data;
using Mandai.Api.Models;
using Microsoft.Data.SqlClient;

namespace Mandai.Api.Services;

public sealed class ReceiptFinancialSummaryService(SqlDatabase db)
{
    public async Task<ReceiptFinancialSummaryDto> GetForDraftAsync(
        int marketId,
        string? propertyNumber,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(propertyNumber))
            return Empty();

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

        return matches.Count != 1
            ? Empty()
            : await GetForPropertyAsync(matches[0].CustomerId, matches[0].PropertyId, cancellationToken);
    }

    public async Task<ReceiptFinancialSummaryDto> GetForPropertyAsync(
        int customerId,
        int propertyId,
        CancellationToken cancellationToken,
        SqlConnection? connection = null,
        SqlTransaction? transaction = null)
    {
        var rows = await db.QueryAsync<ReceiptFinancialSummaryDto>(
            @";WITH PriorReceipts AS
              (
                  SELECT r.ReceiptId,r.TotalAmount,r.PaymentMode,s.CurrentAmount,s.AmountReceived,
                         transactionPayments.Amount AS TransactionPaymentAmount,
                         gatewayPayments.Amount AS GatewayPaymentAmount
                  FROM dbo.Receipts r
                  LEFT JOIN dbo.ReceiptSettlement s ON s.ReceiptId=r.ReceiptId
                  OUTER APPLY
                  (
                      SELECT SUM(CASE WHEN pt.Status='Reversal' THEN -pt.Amount ELSE pt.Amount END) AS Amount
                      FROM dbo.PaymentTransactions pt
                      WHERE pt.ReceiptId=r.ReceiptId AND pt.Status IN ('Success','Reversal')
                  ) transactionPayments
                  OUTER APPLY
                  (
                      SELECT SUM(p.Amount) AS Amount
                      FROM dbo.Payments p
                      WHERE p.ReceiptId=r.ReceiptId AND p.Status='Success'
                  ) gatewayPayments
                  WHERE r.CustomerId=@CustomerId AND r.PropertyId=@PropertyId
                    AND r.Status='Paid' AND r.IsDeleted=0 AND r.DeletedAt IS NULL
              ),
              Totals AS
              (
                  SELECT COALESCE(SUM(COALESCE(CurrentAmount,TotalAmount)),0) AS PreviousAmount,
                         COALESCE(SUM(CASE WHEN AmountReceived IS NOT NULL THEN AmountReceived
                                           WHEN TransactionPaymentAmount IS NOT NULL THEN TransactionPaymentAmount
                                           WHEN GatewayPaymentAmount IS NOT NULL THEN GatewayPaymentAmount
                                           WHEN PaymentMode='Cash' THEN TotalAmount ELSE 0 END),0) AS PreviousAmountPaid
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
                command.Parameters.Add("@CustomerId", SqlDbType.Int).Value = customerId;
                command.Parameters.Add("@PropertyId", SqlDbType.Int).Value = propertyId;
            },
            connection,
            transaction,
            cancellationToken);
        return rows.Count == 0 ? Empty() : rows[0];
    }

    public static ReceiptFinancialSummaryDto Empty() => new(0m, 0m, 0m, 0m, 0m);
}
