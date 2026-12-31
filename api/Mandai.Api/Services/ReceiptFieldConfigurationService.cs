using System.Data;
using Mandai.Api.Models;

namespace Mandai.Api.Services;

public sealed class ReceiptFieldConfigurationService(SqlDatabase db)
{
    private static readonly HashSet<string> SupportedFields = new(StringComparer.Ordinal)
    {
        "PTNNumber", "Market", "ReceiptType", "Peth", "Zone", "SourceNumber",
        "CustomerName", "CustomerMobile", "BusinessType", "PropertyAddress",
        "BaseAmount", "PaymentMode"
    };

    public async Task<IReadOnlyList<ReceiptFieldConfigurationDto>> GetAsync(
        CancellationToken cancellationToken)
    {
        var fields = await db.QueryAsync<ReceiptFieldConfigurationDto>(
            @"SELECT FieldKey,FieldLabel,FieldType,IsVisible,IsRequired,DisplayOrder,
                     ConditionFieldKey,ConditionValue,IsSystemRequired,ConfigVersion
              FROM dbo.ReceiptFieldConfiguration
              ORDER BY DisplayOrder,FieldKey",
            reader => new ReceiptFieldConfigurationDto(
                reader.GetString(0), reader.GetString(1), reader.GetString(2),
                reader.GetBoolean(3), reader.GetBoolean(4), reader.GetInt32(5),
                reader.IsDBNull(6) ? null : reader.GetString(6),
                reader.IsDBNull(7) ? null : reader.GetString(7),
                reader.GetBoolean(8), reader.GetInt32(9)),
            cancellationToken: cancellationToken);

        if (fields.Count != SupportedFields.Count ||
            fields.Any(field => !SupportedFields.Contains(field.FieldKey)))
            throw new InvalidDataException(
                "Receipt field configuration does not match the supported source fields.");

        foreach (var field in fields)
        {
            if (!IsSupportedFieldType(field.FieldKey, field.FieldType))
                throw new InvalidDataException(
                    $"Receipt field configuration has an unsupported type for {field.FieldKey}.");
            if (!IsSupportedCondition(field.ConditionFieldKey, field.ConditionValue))
                throw new InvalidDataException(
                    $"Receipt field configuration has an unsupported condition for {field.FieldKey}.");
        }

        return fields;
    }

    public async Task<ApiError?> ValidateRequiredAsync(
        CreateReceiptRequest request,
        string receiptType,
        string? paymentMode,
        CancellationToken cancellationToken)
    {
        var fields = await GetAsync(cancellationToken);
        return ValidateRequired(fields, request, receiptType, paymentMode);
    }

    public static ApiError? ValidateRequired(
        IReadOnlyList<ReceiptFieldConfigurationDto> fields,
        CreateReceiptRequest request,
        string receiptType,
        string? paymentMode)
    {
        foreach (var field in fields)
        {
            if (!IsVisibleForType(field, receiptType) ||
                !IsRequiredForType(field) ||
                field.FieldKey.Equals("PTNNumber", StringComparison.OrdinalIgnoreCase))
                continue;
            if (field.FieldKey == "PaymentMode" && paymentMode is null)
                continue;
            if (field.FieldKey == "BaseAmount" && request.BaseAmount is null && paymentMode is null)
                continue;

            var value = field.FieldKey switch
            {
                "Market" => request.MarketId > 0 ? "selected" : null,
                "ReceiptType" => request.ReceiptTypeId > 0 ? "selected" : null,
                "Peth" => request.PethId.HasValue ? "selected" : null,
                "Zone" => request.ZoneId.HasValue ? "selected" : null,
                "SourceNumber" => request.PropertyNumber,
                "CustomerName" => request.CustomerName,
                "CustomerMobile" => request.CustomerMobile,
                "BusinessType" => request.BusinessType,
                "PropertyAddress" => request.ApplicantAddress,
                "BaseAmount" => request.BaseAmount?.ToString(),
                "PaymentMode" => paymentMode,
                _ => null
            };

            if (string.IsNullOrWhiteSpace(value))
                return new ApiError("receipt_field_required", $"Enter {field.FieldLabel}.");
        }

        return null;
    }

    public static bool IsVisibleForType(
        ReceiptFieldConfigurationDto field,
        string receiptType)
    {
        if (!field.IsSystemRequired && !field.IsVisible)
            return false;
        if (string.IsNullOrWhiteSpace(field.ConditionFieldKey) ||
            string.IsNullOrWhiteSpace(field.ConditionValue))
            return true;
        if (!field.ConditionFieldKey.Equals("ReceiptType", StringComparison.OrdinalIgnoreCase))
            return false;

        foreach (var expected in field.ConditionValue.Split('|'))
        {
            var value = expected.Trim();
            if (value.Equals("FERI", StringComparison.OrdinalIgnoreCase) &&
                AccessService.IsPheriType(receiptType))
                return true;
            if (value.Equals(receiptType.Trim(), StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    public static bool IsRequiredForType(ReceiptFieldConfigurationDto field) =>
        !field.FieldKey.Equals("PTNNumber", StringComparison.OrdinalIgnoreCase) &&
        (field.IsSystemRequired || field.IsRequired);

    private static bool IsSupportedFieldType(string fieldKey, string fieldType) =>
        fieldKey switch
        {
            "PTNNumber" or "SourceNumber" => fieldType == "Text",
            "Market" or "ReceiptType" or "Peth" or "Zone" or "PaymentMode" =>
                fieldType == "Select",
            "CustomerName" => fieldType is "Text" or "Multiline",
            "CustomerMobile" => fieldType is "Phone" or "Text",
            "BusinessType" => fieldType is "Text" or "Multiline" or "ReadOnly",
            "PropertyAddress" => fieldType is "Multiline" or "Text",
            "BaseAmount" => fieldType == "Money",
            _ => false
        };

    private static bool IsSupportedCondition(string? fieldKey, string? value)
    {
        if (string.IsNullOrWhiteSpace(fieldKey) && string.IsNullOrWhiteSpace(value))
            return true;
        if (!string.Equals(fieldKey, "ReceiptType", StringComparison.OrdinalIgnoreCase))
            return false;

        return value is "GALE|OTA" or "HAWKER" or "GALE|OTA|HAWKER" or "FERI";
    }
}
