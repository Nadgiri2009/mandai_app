using System.ComponentModel.DataAnnotations;
using Mandai.Api.Models;

namespace Mandai.Api.Tests;

public sealed class EmployeeContractTests
{
    [Theory]
    [InlineData("9876543210", true)]
    [InlineData("987654321", false)]
    [InlineData("98765432101", false)]
    [InlineData("98765A3210", false)]
    public void CreateRequest_RequiresTenDigitMobile(string mobileNumber, bool isValid)
    {
        var request = new CreateEmployeeRequest
        {
            MobileNumber = mobileNumber,
            FullName = "Test Employee",
            RoleId = 2
        };

        Assert.Equal(isValid, Validate(request).Count == 0);
    }

    [Fact]
    public void CreateRequest_RequiresNameAndRole()
    {
        var request = new CreateEmployeeRequest
        {
            MobileNumber = "9876543210",
            FullName = "",
            RoleId = 0
        };

        var errors = Validate(request);

        Assert.Contains(errors, error => error.MemberNames.Contains(nameof(request.FullName)));
        Assert.Contains(errors, error => error.MemberNames.Contains(nameof(request.RoleId)));
    }

    private static List<ValidationResult> Validate(object value)
    {
        var errors = new List<ValidationResult>();
        Validator.TryValidateObject(value, new ValidationContext(value), errors, true);
        return errors;
    }
}
