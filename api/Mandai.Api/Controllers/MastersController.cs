using System.Data;
using Mandai.Api.Models;
using Mandai.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Mandai.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/masters")]
public sealed class MastersController(SqlDatabase db, AccessService access) : ControllerBase
{
    [HttpGet("markets")]
    public async Task<IActionResult> Markets(CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(cancellationToken)) return Forbid();
        var rows = await db.QueryAsync<MarketDto>(
            @"SELECT MarketId,MarketCode,MarketName,MarketNameMr,Address,Ward,IsActive
              FROM dbo.Markets ORDER BY MarketName",
            reader => new MarketDto(reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetString(3),
                reader.IsDBNull(4) ? null : reader.GetString(4),
                reader.IsDBNull(5) ? null : reader.GetString(5), reader.GetBoolean(6)),
            cancellationToken: cancellationToken);
        return Ok(rows);
    }

    [HttpGet("receipt-types")]
    public async Task<IActionResult> ReceiptTypes(CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(cancellationToken)) return Forbid();
        var rows = await db.QueryAsync<ReceiptTypeDto>(
            @"SELECT ReceiptTypeId,TypeName,FixedBaseAmount,FixedCGSTAmount,FixedSGSTAmount
              FROM dbo.ReceiptTypes ORDER BY TypeName",
            reader => new ReceiptTypeDto(reader.GetInt32(0), reader.GetString(1),
                reader.IsDBNull(2) ? null : reader.GetDecimal(2),
                reader.IsDBNull(3) ? null : reader.GetDecimal(3),
                reader.IsDBNull(4) ? null : reader.GetDecimal(4)),
            cancellationToken: cancellationToken);
        return Ok(rows);
    }

    [HttpGet("gst-configurations")]
    public async Task<IActionResult> GstConfigurations(CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(cancellationToken)) return Forbid();
        var rows = await db.QueryAsync<GstConfigurationDto>(
            @"SELECT ConfigId,MarketId,CGSTPercent,SGSTPercent,ParvanaFeeAmount,EffectiveFrom,EffectiveTo
              FROM dbo.GSTConfiguration ORDER BY EffectiveFrom DESC,MarketId",
            reader => new GstConfigurationDto(reader.GetInt32(0), reader.IsDBNull(1) ? null : reader.GetInt32(1),
                reader.GetDecimal(2), reader.GetDecimal(3), reader.GetDecimal(4),
                DateOnly.FromDateTime(reader.GetDateTime(5)),
                reader.IsDBNull(6) ? null : DateOnly.FromDateTime(reader.GetDateTime(6))),
            cancellationToken: cancellationToken);
        return Ok(rows);
    }

    [HttpGet("business-types")]
    public async Task<IActionResult> BusinessTypes(CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(cancellationToken)) return Forbid();
        var rows = await db.QueryAsync<NamedMasterDto>(
            @"SELECT BusinessTypeId,Name,NameMr,IsActive FROM dbo.BusinessTypes ORDER BY Name",
            reader => new NamedMasterDto(reader.GetInt32(0), reader.GetString(1),
                reader.IsDBNull(2) ? null : reader.GetString(2), reader.GetBoolean(3)),
            cancellationToken: cancellationToken);
        return Ok(rows);
    }

    [HttpGet("education-types")]
    public async Task<IActionResult> EducationTypes(CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(cancellationToken)) return Forbid();
        var rows = await db.QueryAsync<NamedMasterDto>(
            @"SELECT EducationTypeId,Name,NameMr,IsActive FROM dbo.EducationTypes ORDER BY Name",
            reader => new NamedMasterDto(reader.GetInt32(0), reader.GetString(1),
                reader.IsDBNull(2) ? null : reader.GetString(2), reader.GetBoolean(3)),
            cancellationToken: cancellationToken);
        return Ok(rows);
    }

    [HttpGet("account-heads")]
    public async Task<IActionResult> AccountHeads(CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(cancellationToken)) return Forbid();
        var rows = await db.QueryAsync<IdNameDto>(
            @"SELECT AccountHeadId,AccountHeadName FROM dbo.AccountHeads WHERE IsActive=1 ORDER BY AccountHeadName",
            reader => new IdNameDto(reader.GetInt32(0), reader.GetString(1)),
            cancellationToken: cancellationToken);
        return Ok(rows);
    }

    [HttpGet("roles")]
    public async Task<IActionResult> Roles(CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(cancellationToken)) return Forbid();
        var rows = await db.QueryAsync<RoleDto>(
            @"SELECT RoleId,RoleName,IsActive FROM dbo.Roles ORDER BY RoleName",
            reader => new RoleDto(reader.GetInt32(0), reader.GetString(1), reader.GetBoolean(2)),
            cancellationToken: cancellationToken);
        return Ok(rows);
    }

    [HttpGet("employees")]
    public async Task<IActionResult> Employees(CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(cancellationToken)) return Forbid();
        var rows = await db.QueryAsync<EmployeeDto>(
            @"SELECT u.UserId,u.EmployeeSerialNo,u.FullName,u.MobileNumber,u.Email,r.RoleName,u.IsActive
              FROM dbo.Users u INNER JOIN dbo.Roles r ON r.RoleId=u.RoleId ORDER BY u.FullName",
            reader => new EmployeeDto(reader.GetInt32(0), reader.GetInt32(1), reader.GetString(2),
                reader.GetString(3), reader.IsDBNull(4) ? null : reader.GetString(4),
                reader.GetString(5), reader.GetBoolean(6)),
            cancellationToken: cancellationToken);
        return Ok(rows);
    }

    private async Task<bool> CanManageAsync(CancellationToken cancellationToken) =>
        AccessService.Role(User) is "SuperAdmin" or "Admin" &&
        await access.HasPermissionAsync(User, "Master.View", cancellationToken);
}

public sealed record GstConfigurationDto(int ConfigId, int? MarketId, decimal CgstPercent,
    decimal SgstPercent, decimal ParvanaFeeAmount, DateOnly EffectiveFrom, DateOnly? EffectiveTo);
public sealed record NamedMasterDto(int Id, string Name, string? NameMr, bool IsActive);
public sealed record IdNameDto(int Id, string Name);
public sealed record RoleDto(int RoleId, string RoleName, bool IsActive);
public sealed record EmployeeDto(int UserId, int EmployeeSerialNo, string FullName, string MobileNumber,
    string? Email, string RoleName, bool IsActive);
