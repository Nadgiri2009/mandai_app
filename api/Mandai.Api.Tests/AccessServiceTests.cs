using Mandai.Api.Services;

namespace Mandai.Api.Tests;

public sealed class AccessServiceTests
{
    [Theory]
    [InlineData("Market Officer", true)]
    [InlineData("Employee", false)]
    [InlineData("Admin", false)]
    [InlineData("SuperAdmin", false)]
    [InlineData("Auditor", false)]
    public void RequiresMarketAssignment_ReturnsConfiguredRolePolicy(
        string role,
        bool expected)
    {
        Assert.Equal(expected, AccessService.RequiresMarketAssignment(role));
    }
}
