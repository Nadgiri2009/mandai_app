namespace Mandai.Api.Services;

public sealed record ReceiptPrice(decimal BaseAmount, decimal CgstAmount, decimal SgstAmount,
    decimal ParvanaFeeAmount, decimal TotalAmount);

public static class ReceiptPricing
{
    public static ReceiptPrice CalculateOtaGale(decimal baseAmount, decimal parvanaFee)
    {
        var cgst = Math.Round(baseAmount * 9m / 100m, 2, MidpointRounding.ToEven);
        var sgst = Math.Round(baseAmount * 9m / 100m, 2, MidpointRounding.ToEven);
        return new ReceiptPrice(baseAmount, cgst, sgst, parvanaFee,
            baseAmount + cgst + sgst + parvanaFee);
    }

    public static ReceiptPrice CalculatePheri(decimal baseAmount, decimal cgst, decimal sgst) =>
        new(baseAmount, cgst, sgst, 0m, baseAmount + cgst + sgst);

    public static (DateTime Start, DateTime End, string Label) FinancialYear(DateTime date)
    {
        var startYear = date.Month >= 4 ? date.Year : date.Year - 1;
        var start = new DateTime(startYear, 4, 1, 0, 0, 0, DateTimeKind.Utc);
        var end = start.AddYears(1).AddDays(-1);
        return (start, end, $"{startYear}-{(startYear + 1) % 100:00}");
    }
}
