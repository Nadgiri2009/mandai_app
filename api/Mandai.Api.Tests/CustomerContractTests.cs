using System.ComponentModel.DataAnnotations;
using Mandai.Api.Models;
using Mandai.Api.Services;

namespace Mandai.Api.Tests;

public sealed class CustomerContractTests
{
    [Theory]
    [InlineData(" 4300100631.0 ", "4300100631")]
    [InlineData("436300816.0", "436300816")]
    [InlineData("0001001.0", "0001001")]
    [InlineData("4300100631", "4300100631")]
    [InlineData("PTN-17.0", "PTN-17.0")]
    public void CustomerPtnNumber_NormalizesExcelIntegerSuffixOnly(
        string value,
        string expected)
    {
        Assert.Equal(expected, CustomerPtnNumber.NormalizeForLookup(value));
    }

    [Theory]
    [InlineData("9876543210", true)]
    [InlineData("987654321", false)]
    [InlineData("98765432101", false)]
    [InlineData("98765A3210", false)]
    public void CreateRequest_RequiresTenDigitMobile(string mobileNumber, bool isValid)
    {
        var request = new CreateCustomerRequest
        {
            MobileNumber = mobileNumber,
            FullName = "Test Customer"
        };

        Assert.Equal(isValid, Validate(request).Count == 0);
    }

    [Fact]
    public void UpdateRequest_RejectsInvalidEmail()
    {
        var request = new UpdateCustomerRequest
        {
            MobileNumber = "9876543210",
            FullName = "Test Customer",
            Email = "not-an-email"
        };

        Assert.Contains(
            Validate(request),
            error => error.MemberNames.Contains(nameof(request.Email)));
    }

    [Fact]
    public void PreferLatestMarket2Rows_UsesMarket2WithoutLegacyAmbiguity()
    {
        var legacy = new CustomerLookupDto(
            "Gale", "501200012", "शिवलिंगप्पा चन्नाप्पा गौडगांव",
            null, "12", null, null, "भाजी पाला", null, null);
        legacy = legacy with { IsAmbiguous = true, PropertyMatchCount = 1 };
        var market2 = new CustomerLookupDto(
            "Gale", "501200012", "शिवलिंगप्पा चन्नाप्पा गौडगांव",
            null, "12", "12", null, "भाजी पाला", null, null);
        market2 = market2 with
        {
            MarketId = 23,
            MandaiCode = "5",
            IsMarket2 = true,
            PropertyMatchCount = 1,
            IdentityMatchCount = 0,
            IsAmbiguous = false
        };

        var result = CustomerPtnLookupService.PreferLatestMarket2Rows(
            new[] { legacy },
            Array.Empty<CustomerLookupDto>(),
            new[] { market2 });

        var row = Assert.Single(result);
        Assert.True(row.IsMarket2);
        Assert.Equal("501200012", row.PtnNumber);
        Assert.Equal("12", row.GaleNumber);
        Assert.Equal(23, row.MarketId);
        Assert.False(row.IsAmbiguous);
    }

    private static List<ValidationResult> Validate(object value)
    {
        var errors = new List<ValidationResult>();
        Validator.TryValidateObject(value, new ValidationContext(value), errors, true);
        return errors;
    }
}
