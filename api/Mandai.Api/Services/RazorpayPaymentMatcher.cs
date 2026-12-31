using System.Text.Json;

namespace Mandai.Api.Services;

public sealed record CapturedRazorpayPayment(string PaymentId, string Json);

public static class RazorpayPaymentMatcher
{
    public static IReadOnlyList<CapturedRazorpayPayment> FindCapturedPayments(
        string paymentsJson,
        string orderId,
        int expectedAmountPaise)
    {
        using var document = JsonDocument.Parse(paymentsJson);
        if (document.RootElement.ValueKind != JsonValueKind.Object ||
            !document.RootElement.TryGetProperty("items", out var items) ||
            items.ValueKind != JsonValueKind.Array)
            return Array.Empty<CapturedRazorpayPayment>();

        var matches = new List<CapturedRazorpayPayment>();
        foreach (var payment in items.EnumerateArray())
        {
            if (!IsMatchingCapturedPayment(payment, orderId, expectedAmountPaise) ||
                !payment.TryGetProperty("id", out var id) ||
                id.ValueKind != JsonValueKind.String ||
                string.IsNullOrWhiteSpace(id.GetString()))
                continue;
            matches.Add(new CapturedRazorpayPayment(id.GetString()!, payment.GetRawText()));
        }
        return matches;
    }

    public static bool IsMatchingCapturedPayment(
        JsonElement payment,
        string orderId,
        int expectedAmountPaise) =>
        payment.ValueKind == JsonValueKind.Object &&
        payment.TryGetProperty("status", out var status) &&
        status.ValueKind == JsonValueKind.String &&
        status.GetString() == "captured" &&
        payment.TryGetProperty("order_id", out var providerOrder) &&
        providerOrder.ValueKind == JsonValueKind.String &&
        providerOrder.GetString() == orderId &&
        payment.TryGetProperty("amount", out var providerAmount) &&
        providerAmount.ValueKind == JsonValueKind.Number &&
        providerAmount.TryGetInt32(out var amountPaise) &&
        amountPaise == expectedAmountPaise &&
        payment.TryGetProperty("currency", out var providerCurrency) &&
        providerCurrency.ValueKind == JsonValueKind.String &&
        providerCurrency.GetString() == "INR";
}
