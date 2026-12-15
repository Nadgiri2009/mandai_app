using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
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

    [Fact]
    public void PheriPrice_UsesLegacyDefaultsWhenFixedBaseIsNotConfigured()
    {
        var result = ReceiptPricing.CalculatePheri(null, null, null, null, false);

        Assert.Equal(PheriPricingFailure.None, result.Failure);
        Assert.Equal(new ReceiptPrice(4100m, 450m, 450m, 0m, 5000m), result.Price);
        Assert.Null(result.BaseAmountOverrideReason);
    }

    [Fact]
    public void PheriPrice_RejectsFixedBaseChangeForNonAdmin()
    {
        var result = ReceiptPricing.CalculatePheri(4100m, 450m, 450m, 4200m, false);

        Assert.Equal(PheriPricingFailure.BaseAmountFixed, result.Failure);
        Assert.Null(result.Price);
    }

    [Fact]
    public void PheriPrice_AdminOverrideKeepsConfiguredTaxAndRecordsReason()
    {
        var result = ReceiptPricing.CalculatePheri(4100m, 450m, 450m, 4200m, true);

        Assert.Equal(PheriPricingFailure.None, result.Failure);
        Assert.Equal(new ReceiptPrice(4200m, 450m, 450m, 0m, 5100m), result.Price);
        Assert.Equal("Admin override", result.BaseAmountOverrideReason);
    }

    [Theory]
    [InlineData(0.01, true)]
    [InlineData(100.001, false)]
    [InlineData(-1, false)]
    [InlineData(10000000000, false)]
    public void BaseAmount_EnforcesPositiveSqlDecimalPrecision(decimal amount, bool expected)
    {
        Assert.Equal(expected, ReceiptPricing.IsValidBaseAmount(amount));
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
    public async Task DevelopmentOtp_RejectsAnyAccountFromNonLoopbackAddress()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:MandaiDb"] = "Server=localhost;Database=MandaiSystemDb;Trusted_Connection=True",
                ["Auth:EnableDevelopmentOtp"] = "true"
            })
            .Build();
        var service = new OtpService(
            new SqlDatabase(configuration),
            configuration,
            new TestHttpClientFactory(),
            new TestHostEnvironment());

        await Assert.ThrowsAsync<OtpDevelopmentLoopbackException>(
            () => service.RequestAsync("0987654321", "192.0.2.1", CancellationToken.None));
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
    public void ReceiptDraft_RoundTripsPheriParticulars()
    {
        var request = new CreateReceiptRequest(
            1, 2, "Example applicant", "9876543210", null,
            "Main Road", "Vegetables", new DateOnly(2026, 4, 1))
        {
            Particulars = "Feri Parvana Fee",
            BaseAmount = 4100m
        };
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);

        var json = JsonSerializer.Serialize(request, options);
        var deserialized = JsonSerializer.Deserialize<CreateReceiptRequest>(json, options);

        Assert.Contains("\"particulars\":\"Feri Parvana Fee\"", json);
        Assert.NotNull(deserialized);
        Assert.Equal("Feri Parvana Fee", deserialized.Particulars);
        Assert.Equal(4100m, deserialized.BaseAmount);
    }

    [Fact]
    public void ReceiptDraft_AllowsOmittedPropertyNumber()
    {
        const string json =
            """{"marketId":1,"receiptTypeId":2,"customerName":"Example applicant","customerMobile":"9876543210"}""";

        var request = JsonSerializer.Deserialize<CreateReceiptRequest>(
            json, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.NotNull(request);
        Assert.Null(request.PropertyNumber);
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

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = nameof(ReceiptPricingTests);
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class TestHttpClientFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new();
    }
}
