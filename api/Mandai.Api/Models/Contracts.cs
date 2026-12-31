using System.ComponentModel.DataAnnotations;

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
public sealed record PethDto(int PethId, int ExternalPethId, string PethNameMr, string PethNameEn);
public sealed record ZoneDto(int ZoneId, string ZoneName, string? ZoneNameMr);
public sealed record CustomerLookupDto(
    string SourceType, string PtnNumber, string? MarathiName, string? MobileNumber,
    string? GaleNumber, string? OtaNumber, string? PropertyNumber, string? BusinessType,
    int? CustomerId, int? PropertyId)
{
    public int? MarketId { get; init; }
    public string? MandaiCode { get; init; }
    public bool IsMarket2 { get; init; }
    public int PropertyMatchCount { get; init; }
    public int IdentityMatchCount { get; init; }
    public bool IsAmbiguous { get; init; }
}
public sealed record PropertyDetailsDto(
    int PropertyId, int MarketId, string OtaGaleNo, string? GaleLocation,
    string? GaleOwner, string? OwnerAddress, string? OwnerMobileNumber,
    string? OwnerPermanentLocation, bool? GstRegistered, string? Gstin, string? BankAccountNumber,
    string? AccountHolderName, string? IfscCode, string? Branch,
    string? RentType, decimal? RentAmount);
public sealed record ReceiptFinancialSummaryDto(
    decimal PreviousAmount, decimal PreviousAmountPaid, decimal PreviousOutstandingBalance,
    decimal CurrentAmount, decimal TotalPayableAmount);
/// <summary>Payload for creating a market master record.</summary>
public sealed record CreateMarketRequest
{
    [Required, StringLength(10, MinimumLength = 1)]
    public required string MarketCode { get; init; }

    [Required, StringLength(150, MinimumLength = 1)]
    public required string MarketName { get; init; }

    [StringLength(150)]
    public string? MarketNameMr { get; init; }

    [StringLength(300)]
    public string? Address { get; init; }

    [StringLength(50)]
    public string? Ward { get; init; }
}
/// <summary>Payload for updating a market master record.</summary>
public sealed record UpdateMarketRequest
{
    [Required, StringLength(10, MinimumLength = 1)]
    public required string MarketCode { get; init; }

    [Required, StringLength(150, MinimumLength = 1)]
    public required string MarketName { get; init; }

    [StringLength(150)]
    public string? MarketNameMr { get; init; }

    [StringLength(300)]
    public string? Address { get; init; }

    [StringLength(50)]
    public string? Ward { get; init; }
}
/// <summary>Employee list item used by administrator search and editing.</summary>
public sealed record EmployeeManagementDto(int UserId, int EmployeeSerialNo, string FullName,
    string MobileNumber, string? Email, int RoleId, string RoleName, bool IsActive);
/// <summary>One employee's current or historical market assignment.</summary>
public sealed record EmployeeMarketAssignmentDto(int MarketId, string MarketName,
    bool IsPrimary, bool IsActive, DateOnly AssignedFrom, DateOnly? AssignedTo);
/// <summary>One market to assign to an employee.</summary>
public sealed record EmployeeMarketAssignmentInput(int MarketId, bool IsPrimary);
/// <summary>Complete replacement set for an employee's active market assignments.</summary>
public sealed record UpdateEmployeeMarketAssignmentsRequest
{
    [Required, MaxLength(100)]
    public required List<EmployeeMarketAssignmentInput> Assignments { get; init; }
}
/// <summary>Payload for creating an employee account.</summary>
public sealed record CreateEmployeeRequest
{
    [Required, RegularExpression("^[0-9]{10}$")]
    public required string MobileNumber { get; init; }

    [Required, StringLength(150, MinimumLength = 1)]
    public required string FullName { get; init; }

    [StringLength(150)]
    public string? Email { get; init; }

    [Range(1, int.MaxValue)]
    public required int RoleId { get; init; }
}
/// <summary>Payload for updating an employee account.</summary>
public sealed record UpdateEmployeeRequest
{
    [Required, RegularExpression("^[0-9]{10}$")]
    public required string MobileNumber { get; init; }

    [Required, StringLength(150, MinimumLength = 1)]
    public required string FullName { get; init; }

    [StringLength(150)]
    public string? Email { get; init; }

    [Range(1, int.MaxValue)]
    public required int RoleId { get; init; }
}
public sealed record ReceiptTypeDto(int ReceiptTypeId, string TypeName, decimal? FixedBaseAmount,
    decimal? FixedCgstAmount, decimal? FixedSgstAmount);
public sealed record ReceiptFieldConfigurationDto(
    string FieldKey, string FieldLabel, string FieldType, bool IsVisible, bool IsRequired,
    int DisplayOrder, string? ConditionFieldKey, string? ConditionValue,
    bool IsSystemRequired, int ConfigVersion);
public sealed record CustomerDto(int CustomerId, string FullName, string MobileNumber, string? Email);
/// <summary>Payload for creating a customer without altering receipt history.</summary>
public sealed record CreateCustomerRequest
{
    [Required, RegularExpression("^[0-9]{10}$")]
    public required string MobileNumber { get; init; }

    [Required, StringLength(150, MinimumLength = 1)]
    public required string FullName { get; init; }

    [EmailAddress, StringLength(150)]
    public string? Email { get; init; }
}
/// <summary>Payload for updating a customer's contact details.</summary>
public sealed record UpdateCustomerRequest
{
    [Required, RegularExpression("^[0-9]{10}$")]
    public required string MobileNumber { get; init; }

    [Required, StringLength(150, MinimumLength = 1)]
    public required string FullName { get; init; }

    [EmailAddress, StringLength(150)]
    public string? Email { get; init; }
}
public sealed record ReceiptListDto(long ReceiptId, string ReceiptNumber, DateTime IssueDate,
    string CustomerName, string MarketName, string TypeName, string EmployeeName,
    decimal TotalAmount, string PaymentMode, string Status);
/// <summary>Authorized receipt details returned to the mobile application.</summary>
public sealed record ReceiptDetailDto(long ReceiptId, string ReceiptNumber, DateTime IssueDate,
    string FinancialYear, string CustomerName, string CustomerMobile, string MarketName, string TypeName,
    string EmployeeName, decimal BaseAmount, decimal CgstAmount, decimal SgstAmount, decimal ParvanaFeeAmount,
    decimal TotalAmount, string AmountInWords, string PaymentMode, string Status, string? PropertyNumber,
    string? ApplicantAddress, string? BusinessType, DateOnly? LicenseValidFrom,
    DateOnly? LicenseValidTo, string? Particulars = null)
{
    public int? PethId { get; init; }
    public string? PethNameMr { get; init; }
    public string? PethNameEn { get; init; }
    public int? ZoneId { get; init; }
    public string? ZoneName { get; init; }
    public string? ZoneNameMr { get; init; }
    public decimal PreviousAmount { get; init; }
    public decimal PreviousAmountPaid { get; init; }
    public decimal PreviousOutstandingBalance { get; init; }
    public decimal CurrentAmount { get; init; }
    public decimal AmountReceived { get; init; }
    public decimal RemainingPendingAmount { get; init; }
    public string? GaleLocation { get; init; }
    public string? GaleOwner { get; init; }
    public string? OwnerAddress { get; init; }
    public string? OwnerMobileNumber { get; init; }
    public string? OwnerPermanentLocation { get; init; }
    public bool? GstRegistered { get; init; }
    public string? Gstin { get; init; }
    public string? BankAccountNumber { get; init; }
    public string? AccountHolderName { get; init; }
    public string? IfscCode { get; init; }
    public string? Branch { get; init; }
    public string? RentType { get; init; }
    public decimal? RentAmount { get; init; }
}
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
    public string? PtnNumber { get; init; }
    public int? PethId { get; init; }
    public int? ZoneId { get; init; }

    /// <summary>The receipt line particulars required for Pheri Parvana receipts.</summary>
    public string? Particulars { get; init; }

    /// <summary>The requested base amount; taxes and fees remain server-calculated.</summary>
    public decimal? BaseAmount { get; init; }

    /// <summary>The amount paid in this transaction; omitted means full payment.</summary>
    public decimal? AmountReceived { get; init; }
    public bool? GstRegistered { get; init; }
    public string? Gstin { get; init; }
    public string? BankAccountNumber { get; init; }
    public string? AccountHolderName { get; init; }
    public string? IfscCode { get; init; }
    public string? Branch { get; init; }
}
public sealed record ReceiptCreatedDto(long ReceiptId, string ReceiptNumber, string FinancialYear,
    decimal BaseAmount, decimal CgstAmount, decimal SgstAmount, decimal ParvanaFeeAmount,
    decimal TotalAmount, string Status, string PaymentMode)
{
    public decimal AmountReceived { get; init; }
    public decimal RemainingPendingAmount { get; init; }
}
public sealed record VoidReceiptRequest(string Reason);
public sealed record VerifyPaymentRequest(string OrderId, string PaymentId, string Signature);
public sealed record DashboardDto(decimal TodayTotal, decimal MonthTotal, decimal CashTotal,
    decimal OnlineTotal, int PaidReceiptCount, int PendingReceiptCount,
    IReadOnlyList<DashboardBreakdownDto> Markets, IReadOnlyList<DashboardBreakdownDto> Employees);
public sealed record DashboardBreakdownDto(string Name, decimal TotalAmount, int ReceiptCount);
public sealed record ReportRowDto(string SummaryKey, decimal TotalAmount, int ReceiptCount,
    decimal CgstAmount, decimal SgstAmount, string? MarketName, string? EmployeeName,
    string? PaymentMode)
{
    public decimal BaseAmount { get; init; }
    public decimal ParvanaFeeAmount { get; init; }
    public string? Status { get; init; }
}
public sealed record ReportResponse(IReadOnlyList<ReportRowDto> Items, int TotalCount,
    int Page, int PageSize, decimal TotalAmount)
{
    public long ReceiptCount { get; init; }
    public decimal BaseAmount { get; init; }
    public decimal CgstAmount { get; init; }
    public decimal SgstAmount { get; init; }
    public decimal ParvanaFeeAmount { get; init; }
    public string? ReportFilter { get; init; }
    public string? GroupBy { get; init; }
}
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
    public decimal PreviousAmount { get; init; }
    public decimal PreviousAmountPaid { get; init; }
    public decimal PreviousOutstandingBalance { get; init; }
    public decimal? CurrentAmount { get; init; }
    public decimal? TotalPayableAmount { get; init; }
}
public sealed record PaymentOrderDto(string OrderId, int AmountInPaise, string Currency, string KeyId);
