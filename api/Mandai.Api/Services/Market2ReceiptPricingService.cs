using System.Data;
using Microsoft.Data.SqlClient;

namespace Mandai.Api.Services;

public enum Market2ReceiptPricingFailure
{
    None,
    SourceRecordNotFound,
    SourceRecordAmbiguous,
    BaseAmountNotConfigured,
    TaxesNotConfigured,
    FeeNotConfigured
}

public sealed record Market2ReceiptPricingResult(
    ReceiptPrice? Price,
    Market2ReceiptPricingFailure Failure);

public sealed class Market2ReceiptPricingService(SqlDatabase db)
{
    public async Task<Market2ReceiptPricingResult> GetPriceAsync(
        int marketId,
        string typeName,
        string? ptnNumber,
        string? propertyNumber,
        decimal? requestedBaseAmount,
        CancellationToken cancellationToken)
    {
        var sourceType = typeName.Trim().ToLowerInvariant() switch
        {
            "ota" => "Ota",
            "gale" => "Gale",
            "khulijaga" => "Khulijaga",
            _ => null
        };
        if (sourceType is null)
        {
            throw new ArgumentException("The receipt type is not a Market-2 type.", nameof(typeName));
        }

        var rows = await db.QueryAsync<(decimal? Rent, decimal? Cst, decimal? Gst, decimal? Fee)>(
            @";WITH LatestMarket2Import AS
              (
                  SELECT TOP (1) h.ImportId
                  FROM dbo.MasterImportHistory h
                  INNER JOIN dbo.ExcelImportBatch b
                    ON b.BatchId=h.BatchId AND b.Status='Imported'
                  WHERE h.MasterType='Market2' AND h.Status='Committed'
                  ORDER BY h.ImportId DESC
              ),
              Market2Rows AS
              (
                  SELECT s.WorksheetRow,
                         JSON_VALUE(s.RecordJson,'$.RecordKind') AS RecordKind,
                         NULLIF(LTRIM(RTRIM(JSON_VALUE(s.RecordJson,'$.PTNNumber'))),'') AS PTNNumber,
                         NULLIF(LTRIM(RTRIM(JSON_VALUE(s.RecordJson,'$.GalaOteNumber'))),'') AS SourceNumber,
                         TRY_CONVERT(INT,JSON_VALUE(s.RecordJson,'$.ResolvedMarketId')) AS ResolvedMarketId,
                         TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(s.RecordJson,'$.CurrentRent')) AS CurrentRent,
                         TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(s.RecordJson,'$.CurrentCst')) AS CurrentCst,
                         TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(s.RecordJson,'$.CurrentGst')) AS CurrentGst,
                         TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(s.RecordJson,'$.CurrentParvanaFee')) AS CurrentParvanaFee
                  FROM dbo.ExcelImportStaging s
                  INNER JOIN dbo.MasterImportHistory h ON h.BatchId=s.BatchId
                  INNER JOIN LatestMarket2Import latest ON latest.ImportId=h.ImportId
                  WHERE s.IsValid=1 AND s.IsImported=1 AND h.MasterType='Market2'
                    AND h.Status='Committed'
              ),
              TypedRows AS
              (
                  SELECT r.*,
                         COUNT(*) OVER(PARTITION BY r.PTNNumber) AS PTNMatchCount
                  FROM Market2Rows r
                  WHERE r.RecordKind=@SourceType
              )
              SELECT TOP (2) CurrentRent,CurrentCst,CurrentGst,CurrentParvanaFee
              FROM TypedRows
              WHERE (@PTNNumber IS NULL OR PTNNumber=@PTNNumber)
                AND (@PropertyNumber IS NULL OR SourceNumber=@PropertyNumber OR PTNMatchCount=1)
                AND (ResolvedMarketId IS NULL OR ResolvedMarketId=@MarketId)
              ORDER BY WorksheetRow",
            reader => (
                reader.IsDBNull(0) ? null : reader.GetDecimal(0),
                reader.IsDBNull(1) ? null : reader.GetDecimal(1),
                reader.IsDBNull(2) ? null : reader.GetDecimal(2),
                reader.IsDBNull(3) ? null : reader.GetDecimal(3)),
            command =>
            {
                command.Parameters.Add("@SourceType", SqlDbType.VarChar, 20).Value = sourceType;
                command.Parameters.Add("@PTNNumber", SqlDbType.NVarChar, 30).Value =
                    string.IsNullOrWhiteSpace(ptnNumber) ? DBNull.Value : ptnNumber.Trim();
                command.Parameters.Add("@PropertyNumber", SqlDbType.NVarChar, 30).Value =
                    string.IsNullOrWhiteSpace(propertyNumber) ? DBNull.Value : propertyNumber.Trim();
                command.Parameters.Add("@MarketId", SqlDbType.Int).Value = marketId;
            },
            cancellationToken: cancellationToken);

        if (rows.Count == 0)
        {
            return new Market2ReceiptPricingResult(null, Market2ReceiptPricingFailure.SourceRecordNotFound);
        }

        if (rows.Count > 1)
        {
            return new Market2ReceiptPricingResult(null, Market2ReceiptPricingFailure.SourceRecordAmbiguous);
        }

        var sourceRate = rows[0];
        if (sourceRate.Rent is null or <= 0m)
        {
            return new Market2ReceiptPricingResult(null, Market2ReceiptPricingFailure.BaseAmountNotConfigured);
        }

        decimal cgstPercent;
        decimal sgstPercent;
        if (sourceRate.Cst is >= 0m && sourceRate.Gst is >= 0m)
        {
            cgstPercent = sourceRate.Cst.Value / sourceRate.Rent.Value * 100m;
            sgstPercent = sourceRate.Gst.Value / sourceRate.Rent.Value * 100m;
        }
        else
        {
            var configuredRates = await GetConfiguredTaxRatesAsync(
                marketId, typeName, cancellationToken);
            if (configuredRates is null ||
                configuredRates.Value.Cgst is null ||
                configuredRates.Value.Sgst is null ||
                configuredRates.Value.Cgst is < 0m ||
                configuredRates.Value.Sgst is < 0m)
            {
                return new Market2ReceiptPricingResult(null, Market2ReceiptPricingFailure.TaxesNotConfigured);
            }

            cgstPercent = configuredRates.Value.Cgst.Value;
            sgstPercent = configuredRates.Value.Sgst.Value;
        }

        var fee = sourceRate.Fee;
        if (fee is null or < 0m)
        {
            fee = await GetConfiguredParvanaFeeAsync(marketId, typeName, cancellationToken);
        }

        if (fee is null or < 0m)
        {
            return new Market2ReceiptPricingResult(null, Market2ReceiptPricingFailure.FeeNotConfigured);
        }

        var baseAmount = requestedBaseAmount ?? sourceRate.Rent.Value;
        if (!ReceiptPricing.IsValidBaseAmount(baseAmount))
        {
            return new Market2ReceiptPricingResult(null, Market2ReceiptPricingFailure.BaseAmountNotConfigured);
        }

        return new Market2ReceiptPricingResult(
            ReceiptPricing.CalculateMarket2(baseAmount, cgstPercent, sgstPercent, fee.Value),
            Market2ReceiptPricingFailure.None);
    }

    private async Task<(decimal? Cgst, decimal? Sgst)?> GetConfiguredTaxRatesAsync(
        int marketId,
        string typeName,
        CancellationToken cancellationToken)
    {
        var isKhulijaga = typeName.Equals("Khulijaga", StringComparison.OrdinalIgnoreCase);
        var sql = isKhulijaga
            ? @"SELECT TOP (1) g.CGSTPercent,g.SGSTPercent
                FROM dbo.GSTConfiguration g
                INNER JOIN dbo.ReceiptTypes rt ON rt.ReceiptTypeId=g.ReceiptTypeId
                WHERE rt.TypeName='Khulijaga' AND rt.IsActive=1
                  AND g.MarketId=@MarketId
                  AND g.EffectiveFrom<=CAST(SYSUTCDATETIME() AS DATE)
                  AND (g.EffectiveTo IS NULL OR g.EffectiveTo>=CAST(SYSUTCDATETIME() AS DATE))
                ORDER BY g.EffectiveFrom DESC"
            : @"SELECT TOP (1) CGSTPercent,SGSTPercent
                FROM dbo.GSTConfiguration
                WHERE (MarketId=@MarketId OR MarketId IS NULL)
                  AND ReceiptTypeId IS NULL
                  AND EffectiveFrom<=CAST(SYSUTCDATETIME() AS DATE)
                  AND (EffectiveTo IS NULL OR EffectiveTo>=CAST(SYSUTCDATETIME() AS DATE))
                ORDER BY MarketId DESC,EffectiveFrom DESC";

        var rows = await db.QueryAsync<(decimal? Cgst, decimal? Sgst)>(
            sql,
            reader => (
                reader.IsDBNull(0) ? null : reader.GetDecimal(0),
                reader.IsDBNull(1) ? null : reader.GetDecimal(1)),
            command => command.Parameters.Add("@MarketId", SqlDbType.Int).Value = marketId,
            cancellationToken: cancellationToken);
        return rows.Count == 0 ? null : rows[0];
    }

    private async Task<decimal?> GetConfiguredParvanaFeeAsync(
        int marketId,
        string typeName,
        CancellationToken cancellationToken)
    {
        if (!typeName.Equals("Khulijaga", StringComparison.OrdinalIgnoreCase))
        {
            return await db.ScalarAsync<decimal>(
                "SELECT ParvanaFeeAmount FROM dbo.OtaGaleParvanaConfiguration WHERE ConfigurationId=1",
                cancellationToken: cancellationToken);
        }

        return await db.ScalarAsync<decimal>(
            @"SELECT TOP (1) g.ParvanaFeeAmount
              FROM dbo.GSTConfiguration g
              INNER JOIN dbo.ReceiptTypes rt ON rt.ReceiptTypeId=g.ReceiptTypeId
              WHERE rt.TypeName='Khulijaga' AND rt.IsActive=1
                AND g.MarketId=@MarketId
                AND g.EffectiveFrom<=CAST(SYSUTCDATETIME() AS DATE)
                AND (g.EffectiveTo IS NULL OR g.EffectiveTo>=CAST(SYSUTCDATETIME() AS DATE))
              ORDER BY g.EffectiveFrom DESC",
            command => command.Parameters.Add("@MarketId", SqlDbType.Int).Value = marketId,
            cancellationToken: cancellationToken);
    }
}
