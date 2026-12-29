namespace Mandai.Api.Services;

public sealed record ReceiptPrice(decimal BaseAmount, decimal CgstAmount, decimal SgstAmount,
    decimal ParvanaFeeAmount, decimal TotalAmount);

public enum OtaGalePricingFailure
{
    None,
    RateNotConfigured,
    BaseAmountRequired,
    ManualAmountNotAllowed,
    FeeNotConfigured
}

public sealed record OtaGalePricingResult(
    ReceiptPrice? Price,
    decimal? ConfiguredBaseAmount,
    decimal? ParvanaFeeAmount,
    bool CanEnterBaseAmount,
    bool RequiresManualAmount,
    OtaGalePricingFailure Failure);

public enum PheriPricingFailure
{
    None,
    TaxesNotConfigured,
    BaseAmountFixed
}

public sealed record PheriPricingResult(
    ReceiptPrice? Price,
    PheriPricingFailure Failure,
    string? BaseAmountOverrideReason);

public static class ReceiptPricing
{
    public const decimal DefaultPheriBaseAmount = 4100m;
    public const decimal DefaultPheriTaxAmount = 450m;

    public static ReceiptPrice CalculateOtaGale(decimal baseAmount, decimal parvanaFee)
    {
        var cgst = Math.Round(baseAmount * 9m / 100m, 2, MidpointRounding.ToEven);
        var sgst = Math.Round(baseAmount * 9m / 100m, 2, MidpointRounding.ToEven);
        return new ReceiptPrice(baseAmount, cgst, sgst, parvanaFee,
            baseAmount + cgst + sgst + parvanaFee);
    }

    public static OtaGalePricingResult ResolveOtaGale(
        decimal? fixedBaseAmount,
        decimal? activeRateCardAmount,
        decimal? parvanaFee,
        decimal? requestedBaseAmount,
        bool canEnterBaseAmount)
    {
        var configuredBaseAmount = fixedBaseAmount ?? activeRateCardAmount;
        var requiresManualAmount = configuredBaseAmount is null or <= 0m;
        if (parvanaFee is null or < 0m)
        {
            return new OtaGalePricingResult(null, configuredBaseAmount, parvanaFee,
                canEnterBaseAmount, requiresManualAmount, OtaGalePricingFailure.FeeNotConfigured);
        }

        if (requestedBaseAmount.HasValue &&
            !canEnterBaseAmount &&
            (requiresManualAmount || requestedBaseAmount.Value != configuredBaseAmount))
        {
            return new OtaGalePricingResult(null, configuredBaseAmount, parvanaFee,
                false, requiresManualAmount, requiresManualAmount
                    ? OtaGalePricingFailure.RateNotConfigured
                    : OtaGalePricingFailure.ManualAmountNotAllowed);
        }

        var baseAmount = requestedBaseAmount ??
            (requiresManualAmount ? null : configuredBaseAmount);
        if (baseAmount is null)
        {
            return new OtaGalePricingResult(null, configuredBaseAmount, parvanaFee,
                canEnterBaseAmount, requiresManualAmount, canEnterBaseAmount
                    ? OtaGalePricingFailure.BaseAmountRequired
                    : OtaGalePricingFailure.RateNotConfigured);
        }

        if (!IsValidBaseAmount(baseAmount))
        {
            return new OtaGalePricingResult(null, configuredBaseAmount, parvanaFee,
                canEnterBaseAmount, requiresManualAmount, OtaGalePricingFailure.BaseAmountRequired);
        }

        return new OtaGalePricingResult(
            CalculateOtaGale(baseAmount.Value, parvanaFee.Value),
            configuredBaseAmount,
            parvanaFee,
            canEnterBaseAmount,
            requiresManualAmount,
            OtaGalePricingFailure.None);
    }

    public static ReceiptPrice CalculatePheri(decimal baseAmount, decimal cgst, decimal sgst) =>
        new(baseAmount, cgst, sgst, 0m, baseAmount + cgst + sgst);

    public static PheriPricingResult CalculatePheri(
        decimal? configuredBaseAmount,
        decimal? configuredCgst,
        decimal? configuredSgst,
        decimal? requestedBaseAmount,
        bool mayOverrideFixedAmount)
    {
        var cgst = configuredBaseAmount.HasValue ? configuredCgst : DefaultPheriTaxAmount;
        var sgst = configuredBaseAmount.HasValue ? configuredSgst : DefaultPheriTaxAmount;
        if (cgst is null or <= 0m || sgst is null or <= 0m)
            return new PheriPricingResult(null, PheriPricingFailure.TaxesNotConfigured, null);

        if (configuredBaseAmount.HasValue &&
            requestedBaseAmount.HasValue &&
            requestedBaseAmount.Value != configuredBaseAmount.Value &&
            !mayOverrideFixedAmount)
            return new PheriPricingResult(null, PheriPricingFailure.BaseAmountFixed, null);

        var baseAmount = requestedBaseAmount ?? configuredBaseAmount ?? DefaultPheriBaseAmount;
        var overrideReason = configuredBaseAmount.HasValue &&
            baseAmount != configuredBaseAmount.Value &&
            mayOverrideFixedAmount
                ? "Admin override"
                : null;

        return new PheriPricingResult(
            CalculatePheri(baseAmount, cgst.Value, sgst.Value),
            PheriPricingFailure.None,
            overrideReason);
    }

    public static bool IsValidBaseAmount(decimal? amount) =>
        !amount.HasValue ||
        (amount.Value > 0m &&
         amount.Value <= 9_999_999_999.99m &&
         decimal.Round(amount.Value, 2) == amount.Value);

    public static bool IsValidAmountReceived(decimal amount, decimal totalPayable) =>
        amount > 0m &&
        amount <= totalPayable &&
        decimal.Round(amount, 2) == amount;

    public static (DateTime Start, DateTime End, string Label) FinancialYear(DateTime date)
    {
        var startYear = date.Month >= 4 ? date.Year : date.Year - 1;
        var start = new DateTime(startYear, 4, 1, 0, 0, 0, DateTimeKind.Utc);
        var end = start.AddYears(1).AddDays(-1);
        return (start, end, $"{startYear}-{(startYear + 1) % 100:00}");
    }
}
