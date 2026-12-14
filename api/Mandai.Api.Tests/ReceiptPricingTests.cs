using System.Text.Json;
using Mandai.Api.Models;
using Mandai.Api.Services;

namespace Mandai.Api.Tests;

public sealed class ReceiptPricingTests
{
    [Theory]
    [InlineData(2026, 3, 31, "2025-26")]
    [InlineData(2026, 4, 1, "2026-27")]
    [InlineData(2026, 12, 12, "2026-27")]
    public void FinancialYear_UsesAprilToMarch(int year, int month, int day, string label)
    {
        var fy = ReceiptPricing.FinancialYear(new DateTime(year, month, day, 12, 0, 0, DateTimeKind.Utc));
        Assert.Equal(label, fy.Label);
    }

    [Fact]
    public void OtaGalePrice_CalculatesTaxAndFeeOnServerInputs()
    {
        var price = ReceiptPricing.CalculateOtaGale(1000m, 10m);

        Assert.Equal(90m, price.CgstAmount);
        Assert.Equal(90m, price.SgstAmount);
        Assert.Equal(10m, price.ParvanaFeeAmount);
        Assert.Equal(1190m, price.TotalAmount);
    }

    [Fact]
    public void OtaGalePrice_RoundsEachTaxLineToCents()
    {
        var price = ReceiptPricing.CalculateOtaGale(10.05m, 0m);

        Assert.Equal(0.90m, price.CgstAmount);
        Assert.Equal(0.90m, price.SgstAmount);
        Assert.Equal(11.85m, price.TotalAmount);
    }

    [Theory]
    [InlineData(" Receipt ", true)]
    [InlineData("PHERI PARVANA", true)]
    [InlineData("Feri Parvana", true)]
    [InlineData("OTA", false)]
    public void PheriTypeRule_NormalizesSourceTypeNames(string name, bool expected)
    {
        Assert.Equal(expected, AccessService.IsPheriType(name));
    }

    [Fact]
    public void OtpHashes_AreVerifiedWithoutPlaintextStorage()
    {
        var hash = TokenService.HashOtp("123456");

        Assert.True(TokenService.VerifyOtp(hash, "123456"));
        Assert.False(TokenService.VerifyOtp(hash, "123457"));
    }

    [Fact]
    public void MobileDtos_SerializeWithRequiredCamelCaseKeysAndEmptyArrays()
    {
        var user = new AuthenticatedUserDto(7, 42, "Example User", "0000000000", "Employee", [], []);
        var json = JsonSerializer.Serialize(user, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.Contains("\"userId\":7", json);
        Assert.Contains("\"role\":\"Employee\"", json);
        Assert.Contains("\"permissions\":[]", json);
        Assert.Contains("\"assignedMarkets\":[]", json);

        var pageJson = JsonSerializer.Serialize(new PagedResponse<int>([], 0, 1, 25),
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.Contains("\"items\":[]", pageJson);
        Assert.Contains("\"totalCount\":0", pageJson);
        Assert.Contains("\"page\":1", pageJson);
        Assert.Contains("\"pageSize\":25", pageJson);
    }

    [Fact]
    public void DashboardDto_ExposesMobileExpectedNames()
    {
        var json = JsonSerializer.Serialize(new DashboardDto(1, 2, 3, 4, 5, 6, [], []),
            new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.Contains("\"todayTotal\":1", json);
        Assert.Contains("\"monthTotal\":2", json);
        Assert.Contains("\"cashTotal\":3", json);
        Assert.Contains("\"onlineTotal\":4", json);
        Assert.Contains("\"paidReceiptCount\":5", json);
        Assert.Contains("\"pendingReceiptCount\":6", json);
    }

    [Fact]
    public void PaymentOrderResponse_UsesMobileFieldNames()
    {
        var json = JsonSerializer.Serialize(new PaymentOrderDto("order_1", 119000, "INR", "key"),
            new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.Contains("\"orderId\":\"order_1\"", json);
        Assert.Contains("\"amountInPaise\":119000", json);
        Assert.Contains("\"currency\":\"INR\"", json);
        Assert.Contains("\"keyId\":\"key\"", json);
    }
}
