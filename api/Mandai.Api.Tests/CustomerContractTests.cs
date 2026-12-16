using System.ComponentModel.DataAnnotations;
using Mandai.Api.Models;

namespace Mandai.Api.Tests;

public sealed class CustomerContractTests
{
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

    private static List<ValidationResult> Validate(object value)
    {
        var errors = new List<ValidationResult>();
        Validator.TryValidateObject(value, new ValidationContext(value), errors, true);
        return errors;
    }
}
