using Mandai.Api.Services;

namespace Mandai.Api.Tests;

public sealed class RazorpayPaymentMatcherTests
{
    [Fact]
    public void FindsOnlyCapturedPaymentWithMatchingOrderAmountAndCurrency()
    {
        const string response = """
            {
              "items": [
                { "id": "pay_valid", "order_id": "order_target", "status": "captured", "amount": 12500, "currency": "INR" },
                { "id": "pay_other_order", "order_id": "order_other", "status": "captured", "amount": 12500, "currency": "INR" },
                { "id": "pay_wrong_amount", "order_id": "order_target", "status": "captured", "amount": 12499, "currency": "INR" },
                { "id": "pay_authorized", "order_id": "order_target", "status": "authorized", "amount": 12500, "currency": "INR" },
                { "id": "pay_wrong_currency", "order_id": "order_target", "status": "captured", "amount": 12500, "currency": "USD" }
              ]
            }
            """;

        var match = Assert.Single(
            RazorpayPaymentMatcher.FindCapturedPayments(response, "order_target", 12500));

        Assert.Equal("pay_valid", match.PaymentId);
    }

    [Fact]
    public void ReturnsNoMatchesForInvalidProviderResponseShape()
    {
        var matches = RazorpayPaymentMatcher.FindCapturedPayments(
            """{"items":{}}""", "order_target", 12500);

        Assert.Empty(matches);
    }
}
