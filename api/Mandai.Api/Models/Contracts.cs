namespace Mandai.Api.Models;

public sealed record RequestOtpRequest(string MobileNumber);
public sealed record VerifyOtpRequest(string MobileNumber, string Otp);
public sealed record RefreshRequest(string RefreshToken);
public sealed record LogoutRequest(string RefreshToken);
public sealed record AuthenticatedUserDto(int UserId, int EmployeeSerialNo, string FullName, string MobileNumber,
    string Role, IReadOnlyList<string> Permissions, IReadOnlyList<AssignedMarketDto> AssignedMarkets);
public sealed record AssignedMarketDto(int MarketId, string MarketName, bool IsPrimary);
public sealed record TokenResponse(string AccessToken, string RefreshToken, AuthenticatedUserDto User);
public sealed record PermissionDto(string Code, string Name);
public sealed record MarketDto(int MarketId, string MarketCode, string MarketName, string? MarketNameMr,
    string? Address, string? Ward, bool IsActive);
public sealed record ReceiptTypeDto(int ReceiptTypeId, string TypeName, decimal? FixedBaseAmount,
    decimal? FixedCgstAmount, decimal? FixedSgstAmount);
public sealed record CustomerDto(int CustomerId, string FullName, string MobileNumber, string? Email);
public sealed record ReceiptListDto(long ReceiptId, string ReceiptNumber, DateTime IssueDate,
    string CustomerName, string MarketName, string TypeName, string EmployeeName,
    decimal TotalAmount, string PaymentMode, string Status);
/// <summary>Authorized receipt details returned to the mobile application.</summary>
public sealed record ReceiptDetailDto(long ReceiptId, string ReceiptNumber, DateTime IssueDate,
    string FinancialYear, string CustomerName, string CustomerMobile, string MarketName, string TypeName,
    string EmployeeName, decimal BaseAmount, decimal CgstAmount, decimal SgstAmount, decimal ParvanaFeeAmount,
    decimal TotalAmount, string AmountInWords, string PaymentMode, string Status, string? PropertyNumber,
    string? ApplicantAddress, string? BusinessType, DateOnly? LicenseValidFrom,
    DateOnly? LicenseValidTo, string? Particulars = null);
public sealed record CustomerPropertyDto(string OtaGaleNo, string MarketName);
public sealed record CustomerReceiptDto(long ReceiptId, string ReceiptNumber, DateTime IssueDate,
    decimal TotalAmount, string Status);
public sealed record CustomerDetailsDto(int CustomerId, string FullName, string MobileNumber,
    string? Email, IReadOnlyList<CustomerPropertyDto> Properties,
    IReadOnlyList<CustomerReceiptDto> ReceiptHistory);
/// <summary>Receipt input for a server-calculated quote or receipt creation.</summary>
public sealed record CreateReceiptRequest(int MarketId, int ReceiptTypeId, string CustomerName,
    string CustomerMobile, string? PropertyNumber, string? ApplicantAddress, string? BusinessType,
    DateOnly? LicenseValidFrom)
{
    /// <summary>The receipt line particulars required for Pheri Parvana receipts.</summary>
    public string? Particulars { get; init; }

    /// <summary>The requested base amount; taxes and fees remain server-calculated.</summary>
    public decimal? BaseAmount { get; init; }
}
public sealed record ReceiptCreatedDto(long ReceiptId, string ReceiptNumber, string FinancialYear,
    decimal BaseAmount, decimal CgstAmount, decimal SgstAmount, decimal ParvanaFeeAmount,
    decimal TotalAmount, string Status, string PaymentMode);
public sealed record VoidReceiptRequest(string Reason);
public sealed record VerifyPaymentRequest(string OrderId, string PaymentId, string Signature);
public sealed record DashboardDto(decimal TodayTotal, decimal MonthTotal, decimal CashTotal,
    decimal OnlineTotal, int PaidReceiptCount, int PendingReceiptCount,
    IReadOnlyList<DashboardBreakdownDto> Markets, IReadOnlyList<DashboardBreakdownDto> Employees);
public sealed record DashboardBreakdownDto(string Name, decimal TotalAmount, int ReceiptCount);
public sealed record ReportRowDto(string SummaryKey, decimal TotalAmount, int ReceiptCount,
    decimal CgstAmount, decimal SgstAmount, string? MarketName, string? EmployeeName,
    string? PaymentMode);
public sealed record ReportResponse(IReadOnlyList<ReportRowDto> Items, int TotalCount,
    int Page, int PageSize, decimal TotalAmount);
public sealed record AuditLogDto(long AuditLogId, DateTime Timestamp, string? UserName,
    string? UserRole, string ModuleName, string Action, string EntityType, string? EntityId,
    string? Description, bool Success, string? FailureReason);
public sealed record PagedResponse<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize);
public sealed record ApiError(string Code, string Message);
public sealed record ReceiptQuoteDto(int MarketId, int ReceiptTypeId, string FinancialYear,
    decimal? BaseAmount, decimal? CgstAmount, decimal? SgstAmount, decimal ParvanaFeeAmount, decimal? TotalAmount)
{
    public bool CanEnterBaseAmount { get; init; }
    public bool RequiresManualAmount { get; init; }
}
public sealed record PaymentOrderDto(string OrderId, int AmountInPaise, string Currency, string KeyId);
