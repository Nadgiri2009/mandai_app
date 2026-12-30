namespace Mandai.Api.Services;

public sealed record ReportQueryOptions(
    string GroupBy,
    string ReportFilter,
    string GroupExpression,
    string GroupByExpression,
    string OrderByExpression,
    string FilterExpression,
    string AmountExpression)
{
    public static ReportQueryOptions? TryCreate(
        string? reportType,
        string? groupBy,
        string? reportFilter)
    {
        var legacyType = reportType?.Trim().ToLowerInvariant();
        var resolvedGroup = string.IsNullOrWhiteSpace(groupBy)
            ? legacyType switch
            {
                "monthly-collection" => "month",
                "market-wise" => "market",
                "employee-wise" => "employee",
                "parvana-collection" => "type",
                _ => "date"
            }
            : groupBy.Trim().ToLowerInvariant();
        var resolvedFilter = string.IsNullOrWhiteSpace(reportFilter)
            ? legacyType switch
            {
                "cash-collection" => "cash",
                "online-collection" => "online",
                "gst" => "gst",
                "parvana-collection" => "parvana",
                _ => "collection"
            }
            : reportFilter.Trim().ToLowerInvariant();

        var grouping = resolvedGroup switch
        {
            "date" or "date-wise" or "daily" or "daily-collection" =>
                ("CONVERT(varchar(10),r.IssueDate,23)", "CONVERT(varchar(10),r.IssueDate,23)",
                    "SummaryKey"),
            "month" or "month-wise" or "monthly-collection" =>
                ("CONVERT(varchar(7),r.IssueDate,23)", "CONVERT(varchar(7),r.IssueDate,23)",
                    "SummaryKey"),
            "market" or "market-wise" =>
                ("m.MarketName", "m.MarketName,m.MarketId", "TotalAmount DESC,m.MarketName,m.MarketId"),
            "employee" or "employee-wise" =>
                ("u.FullName", "u.FullName,u.UserId", "TotalAmount DESC,u.FullName,u.UserId"),
            "type" or "receipt-type" or "receipt-type-wise" or "type-wise" =>
                ("rt.TypeName", "rt.TypeName,rt.ReceiptTypeId",
                    "TotalAmount DESC,rt.TypeName,rt.ReceiptTypeId"),
            _ => default
        };
        if (grouping == default)
            return null;

        var filter = resolvedFilter switch
        {
            "collection" or "gst" => ("r.Status='Paid'", "r.TotalAmount"),
            "cash" => ("r.Status='Paid' AND r.PaymentMode='Cash'", "r.TotalAmount"),
            "online" => ("r.Status='Paid' AND r.PaymentMode IS NOT NULL AND r.PaymentMode<>'Cash'",
                "r.TotalAmount"),
            "pending" => ("r.Status='Pending'",
                "COALESCE(r.RemainingPendingAmount,r.TotalAmount)"),
            "parvana" => (
                "r.Status='Paid' AND LOWER(LTRIM(RTRIM(rt.TypeName))) IN " +
                "('receipt','pheri parvana','feri parvana')",
                "r.TotalAmount"),
            _ => default
        };
        if (filter == default)
            return null;

        return new ReportQueryOptions(
            resolvedGroup,
            resolvedFilter,
            grouping.Item1,
            grouping.Item2,
            grouping.Item3,
            filter.Item1,
            filter.Item2);
    }
}
