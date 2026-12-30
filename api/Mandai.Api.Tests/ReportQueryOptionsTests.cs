using Mandai.Api.Services;

namespace Mandai.Api.Tests;

public sealed class ReportQueryOptionsTests
{
    [Theory]
    [InlineData("date-wise", null, null, "date", "collection")]
    [InlineData("cash-collection", null, null, "date", "cash")]
    [InlineData("date-wise", "type", "pending", "type", "pending")]
    [InlineData("date-wise", "market", "online", "market", "online")]
    public void TryCreate_ResolvesReportFiltersAndGrouping(
        string reportType,
        string? groupBy,
        string? reportFilter,
        string expectedGroup,
        string expectedFilter)
    {
        var options = ReportQueryOptions.TryCreate(reportType, groupBy, reportFilter);

        Assert.NotNull(options);
        Assert.Equal(expectedGroup, options.GroupBy);
        Assert.Equal(expectedFilter, options.ReportFilter);
    }

    [Fact]
    public void TryCreate_PendingUsesOutstandingBalanceAndPendingStatus()
    {
        var options = ReportQueryOptions.TryCreate("date-wise", "month", "pending");

        Assert.NotNull(options);
        Assert.Equal("r.Status='Pending'", options.FilterExpression);
        Assert.Equal("COALESCE(r.RemainingPendingAmount,r.TotalAmount)", options.AmountExpression);
        Assert.Equal("CONVERT(varchar(7),r.IssueDate,23)", options.GroupExpression);
    }

    [Theory]
    [InlineData("unsupported", "collection")]
    [InlineData("date", "unsupported")]
    public void TryCreate_RejectsUnknownGroupingOrFilter(string groupBy, string reportFilter)
    {
        Assert.Null(ReportQueryOptions.TryCreate("date-wise", groupBy, reportFilter));
    }
}
