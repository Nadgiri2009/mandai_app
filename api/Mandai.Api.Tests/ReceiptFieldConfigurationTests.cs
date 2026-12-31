using Mandai.Api.Models;
using Mandai.Api.Services;

namespace Mandai.Api.Tests;

public sealed class ReceiptFieldConfigurationTests
{
    [Theory]
    [InlineData("OTA", true)]
    [InlineData("Gale", true)]
    [InlineData("Hawker", true)]
    [InlineData("Khulijaga", false)]
    [InlineData("Pheri Parvana", false)]
    public void SourceNumber_condition_matches_source_receipt_types(
        string receiptType,
        bool expected)
    {
        var field = Field("SourceNumber", isSystemRequired: true,
            conditionFieldKey: "ReceiptType", conditionValue: "GALE|OTA|HAWKER");

        Assert.Equal(expected,
            ReceiptFieldConfigurationService.IsVisibleForType(field, receiptType));
    }

    [Fact]
    public void System_required_zone_is_enforced_from_configuration()
    {
        var fields = new[]
        {
            Field("Zone", isSystemRequired: true, isRequired: false)
        };
        var request = new CreateReceiptRequest(1, 2, "Name", "9876543210", null, null, null, null);

        var error = ReceiptFieldConfigurationService.ValidateRequired(
            fields, request, "Gale", "Cash");

        Assert.Equal("receipt_field_required", error?.Code);
        Assert.Equal("Enter Zone.", error?.Message);
    }

    [Fact]
    public void Optional_zone_does_not_block_receipt_creation()
    {
        var fields = new[]
        {
            Field("Zone", isSystemRequired: false, isRequired: false)
        };
        var request = new CreateReceiptRequest(1, 2, "Name", "9876543210", null, null, null, null);

        var error = ReceiptFieldConfigurationService.ValidateRequired(
            fields, request, "Gale", "Cash");

        Assert.Null(error);
    }

    private static ReceiptFieldConfigurationDto Field(
        string key,
        bool isSystemRequired = false,
        bool isRequired = false,
        string? conditionFieldKey = null,
        string? conditionValue = null) =>
        new(key, key, "Text", true, isRequired, 1, conditionFieldKey,
            conditionValue, isSystemRequired, 1);
}
