using System.Data;

namespace Mandai.Api.Services;

public sealed record OtaGaleConfiguration(decimal? RateCardBaseAmount, decimal? ParvanaFeeAmount);

public interface IOtaGalePricingService
{
    Task<OtaGaleConfiguration> GetConfigurationAsync(
        int marketId,
        int receiptTypeId,
        decimal? fixedBaseAmount,
        CancellationToken cancellationToken);
}

public sealed class OtaGalePricingService(SqlDatabase db) : IOtaGalePricingService
{
    public async Task<OtaGaleConfiguration> GetConfigurationAsync(
        int marketId,
        int receiptTypeId,
        decimal? fixedBaseAmount,
        CancellationToken cancellationToken)
    {
        decimal? rateCardBaseAmount = null;
        if (fixedBaseAmount is null)
        {
            rateCardBaseAmount = await db.ScalarAsync<decimal>(
                @"SELECT TOP (1) Rate FROM dbo.RateCard
                  WHERE MarketId=@Market AND ReceiptTypeId=@Type
                    AND EffectiveFrom<=CAST(SYSUTCDATETIME() AS DATE)
                    AND (EffectiveTo IS NULL OR EffectiveTo>=CAST(SYSUTCDATETIME() AS DATE))
                  ORDER BY EffectiveFrom DESC",
                command =>
                {
                    command.Parameters.Add("@Market", SqlDbType.Int).Value = marketId;
                    command.Parameters.Add("@Type", SqlDbType.Int).Value = receiptTypeId;
                },
                cancellationToken: cancellationToken);
        }

        var parvanaFeeAmount = await db.ScalarAsync<decimal>(
            "SELECT ParvanaFeeAmount FROM dbo.OtaGaleParvanaConfiguration WHERE ConfigurationId=1",
            cancellationToken: cancellationToken);

        return new OtaGaleConfiguration(rateCardBaseAmount, parvanaFeeAmount);
    }
}
