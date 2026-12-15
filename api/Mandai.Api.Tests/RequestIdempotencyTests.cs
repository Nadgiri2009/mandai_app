using System.Security.Cryptography;
using Mandai.Api.Models;
using Mandai.Api.Services;

namespace Mandai.Api.Tests;

public sealed class RequestIdempotencyTests
{
    [Theory]
    [InlineData("0123456789abcdef", true)]
    [InlineData("0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef", true)]
    [InlineData("short", false)]
    [InlineData("0123456789abcde ", false)]
    [InlineData("0123456789abcde/+", false)]
    public void IsValidKey_EnforcesLengthAndAllowedCharacters(string key, bool expected)
    {
        Assert.Equal(expected, RequestIdempotencyService.IsValidKey(key));
    }

    [Fact]
    public void RequestHash_IsStableForTheSamePayloadAndChangesWithPayload()
    {
        var first = new CreateReceiptRequest(
            1, 2, "Customer", "9876543210", "A-10", null, null, null)
        {
            BaseAmount = 100m
        };
        var matching = new CreateReceiptRequest(
            1, 2, "Customer", "9876543210", "A-10", null, null, null)
        {
            BaseAmount = 100m
        };
        var changed = first with { BaseAmount = 101m };

        var firstHash = RequestIdempotencyService.ComputeRequestHash(first);
        var matchingHash = RequestIdempotencyService.ComputeRequestHash(matching);
        var changedHash = RequestIdempotencyService.ComputeRequestHash(changed);

        Assert.True(CryptographicOperations.FixedTimeEquals(firstHash, matchingHash));
        Assert.False(CryptographicOperations.FixedTimeEquals(firstHash, changedHash));
    }

    [Fact]
    public void CompletedResponse_CanBeSerializedAndReplayed()
    {
        var expected = new PaymentOrderDto("order_123", 11800, "INR", "rzp_test");
        var serialized = RequestIdempotencyService.SerializeResponse(expected);
        var actual = RequestIdempotencyService.DeserializeResponse<PaymentOrderDto>(serialized);

        Assert.Equal(expected, actual);
    }
}
