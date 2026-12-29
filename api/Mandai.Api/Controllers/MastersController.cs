using System.Data;
using System.Globalization;
using System.Text.Json;
using Mandai.Api.Models;
using Mandai.Api.Services;
using Microsoft.Data.SqlClient;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Mandai.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/masters")]
public sealed class MastersController(SqlDatabase db, AccessService access) : ControllerBase
{
    /// <summary>Searches customer records for authorized administrators.</summary>
    [HttpGet("customers")]
    [ProducesResponseType(typeof(PagedResponse<CustomerDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> SearchCustomers(
        [FromQuery] string? query,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        if (!await CanManageAsync(cancellationToken)) return Forbid();
        if (page < 1 || pageSize is < 1 or > 100)
            return BadRequest(new ApiError("invalid_paging", "Page must be positive and pageSize must be between 1 and 100."));
        if (query?.Trim().Length > 150)
            return BadRequest(new ApiError("invalid_search", "Search text cannot exceed 150 characters."));

        var term = string.IsNullOrWhiteSpace(query) ? null : $"%{query.Trim()}%";
        var total = await db.ScalarAsync<int>(
            @"SELECT COUNT(*) FROM dbo.Customers
              WHERE @Search IS NULL OR FullName LIKE @Search OR MobileNumber LIKE @Search
                OR COALESCE(Email,'') LIKE @Search",
            command => BindCustomerSearch(command, term),
            cancellationToken: cancellationToken);
        var rows = await db.QueryAsync<CustomerDto>(
            @"SELECT CustomerId,FullName,MobileNumber,Email FROM dbo.Customers
              WHERE @Search IS NULL OR FullName LIKE @Search OR MobileNumber LIKE @Search
                OR COALESCE(Email,'') LIKE @Search
              ORDER BY FullName,CustomerId
              OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY",
            reader => new CustomerDto(reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetString(3)),
            command =>
            {
                BindCustomerSearch(command, term);
                command.Parameters.Add("@Offset", SqlDbType.BigInt).Value = (long)(page - 1) * pageSize;
                command.Parameters.Add("@PageSize", SqlDbType.Int).Value = pageSize;
            }, cancellationToken: cancellationToken);
        return Ok(new PagedResponse<CustomerDto>(rows, total.GetValueOrDefault(), page, pageSize));
    }

    /// <summary>Creates a customer and records the change in the audit log.</summary>
    [HttpPost("customers")]
    [ProducesResponseType(typeof(CustomerDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateCustomer(
        CreateCustomerRequest request,
        CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(cancellationToken)) return Forbid();

        var mobile = request.MobileNumber.Trim();
        var name = request.FullName.Trim();
        var email = NormalizeOptional(request.Email);
        if (name.Length == 0)
            return BadRequest(new ApiError("customer_name_required", "Enter the customer's full name."));

        await using var connection = await db.OpenAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        if (await CustomerMobileExistsAsync(mobile, null, connection, transaction, cancellationToken))
            return Conflict(new ApiError("duplicate_customer_mobile", "A customer with this mobile number already exists."));

        var customerId = await db.ScalarAsync<int>(
            @"INSERT INTO dbo.Customers(MobileNumber,FullName,Email)
              VALUES(@Mobile,@FullName,@Email);
              SELECT CAST(SCOPE_IDENTITY() AS INT);",
            command => BindCustomerValues(command, mobile, name, email),
            connection, transaction, cancellationToken)
            ?? throw new InvalidOperationException("The customer was not created.");
        var customer = new CustomerDto(customerId, name, mobile, email);
        await WriteMasterAuditAsync(connection, transaction, "CREATE", "Customer",
            customerId.ToString(CultureInfo.InvariantCulture), "Customer created.", null, customer, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return CreatedAtAction(nameof(CustomerById), new { customerId }, customer);
    }

    /// <summary>Returns a customer record for authorized administrator editing.</summary>
    [HttpGet("customers/{customerId:int}")]
    [ProducesResponseType(typeof(CustomerDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CustomerById(int customerId, CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(cancellationToken)) return Forbid();
        var customer = await ReadCustomerAsync(customerId, cancellationToken: cancellationToken);
        return customer is null ? NotFound() : Ok(customer);
    }

    /// <summary>Updates customer contact details and preserves linked property and receipt records.</summary>
    [HttpPut("customers/{customerId:int}")]
    [ProducesResponseType(typeof(CustomerDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateCustomer(
        int customerId,
        UpdateCustomerRequest request,
        CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(cancellationToken)) return Forbid();

        var mobile = request.MobileNumber.Trim();
        var name = request.FullName.Trim();
        var email = NormalizeOptional(request.Email);
        if (name.Length == 0)
            return BadRequest(new ApiError("customer_name_required", "Enter the customer's full name."));

        await using var connection = await db.OpenAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        var before = await ReadCustomerAsync(customerId, connection, transaction, cancellationToken);
        if (before is null) return NotFound();
        if (await CustomerMobileExistsAsync(mobile, customerId, connection, transaction, cancellationToken))
            return Conflict(new ApiError("duplicate_customer_mobile", "A customer with this mobile number already exists."));

        var affected = await db.ExecuteAsync(
            @"UPDATE dbo.Customers SET MobileNumber=@Mobile,FullName=@FullName,Email=@Email
              WHERE CustomerId=@CustomerId",
            command =>
            {
                BindCustomerValues(command, mobile, name, email);
                command.Parameters.Add("@CustomerId", SqlDbType.Int).Value = customerId;
            }, connection, transaction, cancellationToken);
        if (affected != 1) return NotFound();

        var after = new CustomerDto(customerId, name, mobile, email);
        await WriteMasterAuditAsync(connection, transaction, "UPDATE", "Customer",
            customerId.ToString(CultureInfo.InvariantCulture), "Customer contact details updated.",
            before, after, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Ok(after);
    }

    /// <summary>
    /// Deletes only an unreferenced customer. Customers linked to properties or receipts
    /// must remain so historical and financial records are preserved.
    /// </summary>
    [HttpDelete("customers/{customerId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteCustomer(int customerId, CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(cancellationToken)) return Forbid();

        await using var connection = await db.OpenAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        var before = await ReadCustomerAsync(customerId, connection, transaction, cancellationToken);
        if (before is null) return NotFound();
        var hasReferences = await db.ScalarAsync<int>(
            @"SELECT CASE WHEN EXISTS (SELECT 1 FROM dbo.PropertyDetails WITH (UPDLOCK,HOLDLOCK)
                            WHERE CustomerId=@CustomerId)
                           OR EXISTS (SELECT 1 FROM dbo.New_Receipts WITH (UPDLOCK,HOLDLOCK)
                            WHERE CustomerId=@CustomerId)
                      THEN 1 ELSE 0 END",
            command => command.Parameters.Add("@CustomerId", SqlDbType.Int).Value = customerId,
            connection, transaction, cancellationToken);
        if (hasReferences.GetValueOrDefault() != 0)
            return Conflict(new ApiError("customer_has_history",
                "This customer is linked to properties or receipts and cannot be deleted."));

        var deleted = await db.ExecuteAsync(
            "DELETE FROM dbo.Customers WHERE CustomerId=@CustomerId",
            command => command.Parameters.Add("@CustomerId", SqlDbType.Int).Value = customerId,
            connection, transaction, cancellationToken);
        if (deleted != 1) return NotFound();
        await WriteMasterAuditAsync(connection, transaction, "DELETE", "Customer",
            customerId.ToString(CultureInfo.InvariantCulture), "Unreferenced customer deleted.",
            before, null, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return NoContent();
    }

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

    /// <summary>Returns a market master record by its identifier.</summary>
    [HttpGet("markets/{marketId:int}")]
    [ProducesResponseType(typeof(MarketDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarketById(int marketId, CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(cancellationToken)) return Forbid();
        var market = await ReadMarketAsync(marketId, cancellationToken: cancellationToken);
        return market is null ? NotFound() : Ok(market);
    }

    /// <summary>Creates a market and records the change in the audit log.</summary>
    [HttpPost("markets")]
    [ProducesResponseType(typeof(MarketDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateMarket(
        CreateMarketRequest request,
        CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(cancellationToken)) return Forbid();

        var code = request.MarketCode.Trim().ToUpperInvariant();
        var name = request.MarketName.Trim();
        var nameMr = NormalizeOptional(request.MarketNameMr);
        var address = NormalizeOptional(request.Address);
        var ward = NormalizeOptional(request.Ward);
        await using var connection = await db.OpenAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        if (await MarketCodeExistsAsync(code, null, connection, transaction, cancellationToken))
        {
            return Conflict(new ApiError("duplicate_market_code", "A market with this code already exists."));
        }

        var marketId = await db.ScalarAsync<int>(
            @"INSERT INTO dbo.Markets(MarketCode,MarketName,MarketNameMr,Address,Ward,IsActive)
              VALUES(@Code,@Name,@NameMr,@Address,@Ward,1);
              SELECT CAST(SCOPE_IDENTITY() AS INT);",
            command => BindMarketValues(command, code, name, nameMr, address, ward),
            connection, transaction, cancellationToken)
            ?? throw new InvalidOperationException("The market was not created.");
        var market = new MarketDto(marketId, code, name, nameMr, address, ward, true);
        await WriteMasterAuditAsync(connection, transaction, "CREATE", "Market", marketId.ToString(CultureInfo.InvariantCulture),
            "Market created.", null, market, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return CreatedAtAction(nameof(MarketById), new { marketId }, market);
    }

    /// <summary>Updates the editable fields of a market and records the change.</summary>
    [HttpPut("markets/{marketId:int}")]
    [ProducesResponseType(typeof(MarketDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateMarket(
        int marketId,
        UpdateMarketRequest request,
        CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(cancellationToken)) return Forbid();

        var code = request.MarketCode.Trim().ToUpperInvariant();
        var name = request.MarketName.Trim();
        var nameMr = NormalizeOptional(request.MarketNameMr);
        var address = NormalizeOptional(request.Address);
        var ward = NormalizeOptional(request.Ward);
        await using var connection = await db.OpenAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        var before = await ReadMarketAsync(marketId, connection, transaction, cancellationToken);
        if (before is null) return NotFound();
        if (await MarketCodeExistsAsync(code, marketId, connection, transaction, cancellationToken))
        {
            return Conflict(new ApiError("duplicate_market_code", "A market with this code already exists."));
        }

        var affected = await db.ExecuteAsync(
            @"UPDATE dbo.Markets
              SET MarketCode=@Code,MarketName=@Name,MarketNameMr=@NameMr,Address=@Address,Ward=@Ward
              WHERE MarketId=@MarketId",
            command =>
            {
                BindMarketValues(command, code, name, nameMr, address, ward);
                command.Parameters.Add("@MarketId", SqlDbType.Int).Value = marketId;
            }, connection, transaction, cancellationToken);
        if (affected != 1) return NotFound();

        var after = new MarketDto(marketId, code, name, nameMr, address, ward, before.IsActive);
        await WriteMasterAuditAsync(connection, transaction, "UPDATE", "Market", marketId.ToString(CultureInfo.InvariantCulture),
            "Market updated.", before, after, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Ok(after);
    }

    /// <summary>Deactivates a market without deleting its receipt history or relationships.</summary>
    [HttpPost("markets/{marketId:int}/deactivate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeactivateMarket(int marketId, CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(cancellationToken)) return Forbid();

        await using var connection = await db.OpenAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        var before = await ReadMarketAsync(marketId, connection, transaction, cancellationToken);
        if (before is null) return NotFound();
        if (!before.IsActive)
        {
            await transaction.CommitAsync(cancellationToken);
            return NoContent();
        }

        var after = before with { IsActive = false };
        var affected = await db.ExecuteAsync(
            "UPDATE dbo.Markets SET IsActive=0 WHERE MarketId=@MarketId AND IsActive=1",
            command => command.Parameters.Add("@MarketId", SqlDbType.Int).Value = marketId,
            connection, transaction, cancellationToken);
        if (affected != 1) return NotFound();
        await WriteMasterAuditAsync(connection, transaction, "DEACTIVATE", "Market",
            marketId.ToString(CultureInfo.InvariantCulture), "Market deactivated.", before, after, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return NoContent();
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

    /// <summary>Searches all employee accounts; an empty query returns every account.</summary>
    [HttpGet("employees/search")]
    [ProducesResponseType(typeof(PagedResponse<EmployeeManagementDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> SearchEmployees(
        [FromQuery] string? query,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        if (!await CanManageAsync(cancellationToken)) return Forbid();
        if (page < 1 || pageSize is < 1 or > 100)
            return BadRequest(new ApiError("invalid_paging", "Page must be positive and pageSize must be between 1 and 100."));
        if (query?.Trim().Length > 150)
            return BadRequest(new ApiError("invalid_search", "Search text cannot exceed 150 characters."));

        var term = string.IsNullOrWhiteSpace(query) ? null : $"%{query.Trim()}%";
        var totalCount = await db.ScalarAsync<int>(
            @"SELECT COUNT(*) FROM dbo.Users u
              INNER JOIN dbo.Roles r ON r.RoleId=u.RoleId
              WHERE @Search IS NULL OR u.FullName LIKE @Search OR u.MobileNumber LIKE @Search
                OR COALESCE(u.Email,'') LIKE @Search OR CONVERT(nvarchar(20),u.EmployeeSerialNo) LIKE @Search
                OR r.RoleName LIKE @Search",
            command => BindEmployeeSearch(command, term),
            cancellationToken: cancellationToken);
        var offset = (long)(page - 1) * pageSize;
        var employees = await db.QueryAsync<EmployeeManagementDto>(
            @"SELECT u.UserId,u.EmployeeSerialNo,u.FullName,u.MobileNumber,u.Email,u.RoleId,r.RoleName,u.IsActive
              FROM dbo.Users u
              INNER JOIN dbo.Roles r ON r.RoleId=u.RoleId
              WHERE @Search IS NULL OR u.FullName LIKE @Search OR u.MobileNumber LIKE @Search
                OR COALESCE(u.Email,'') LIKE @Search OR CONVERT(nvarchar(20),u.EmployeeSerialNo) LIKE @Search
                OR r.RoleName LIKE @Search
              ORDER BY u.FullName,u.UserId
              OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY",
            reader => new EmployeeManagementDto(reader.GetInt32(0), reader.GetInt32(1),
                reader.GetString(2), reader.GetString(3), reader.IsDBNull(4) ? null : reader.GetString(4),
                reader.GetInt32(5), reader.GetString(6), reader.GetBoolean(7)),
            command =>
            {
                BindEmployeeSearch(command, term);
                command.Parameters.Add("@Offset", SqlDbType.BigInt).Value = offset;
                command.Parameters.Add("@PageSize", SqlDbType.Int).Value = pageSize;
            }, cancellationToken: cancellationToken);
        return Ok(new PagedResponse<EmployeeManagementDto>(
            employees, totalCount.GetValueOrDefault(), page, pageSize));
    }

    /// <summary>Returns an employee account for administrator editing.</summary>
    [HttpGet("employees/{employeeId:int}")]
    [ProducesResponseType(typeof(EmployeeManagementDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> EmployeeById(int employeeId, CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(cancellationToken)) return Forbid();
        var employee = await ReadEmployeeAsync(employeeId, cancellationToken: cancellationToken);
        return employee is null ? NotFound() : Ok(employee);
    }

    /// <summary>Creates an employee account and records the change in the audit log.</summary>
    [HttpPost("employees")]
    [ProducesResponseType(typeof(EmployeeManagementDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateEmployee(
        CreateEmployeeRequest request,
        CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(cancellationToken)) return Forbid();

        var mobile = request.MobileNumber.Trim();
        var name = request.FullName.Trim();
        var email = NormalizeOptional(request.Email);
        if (name.Length == 0)
            return BadRequest(new ApiError("employee_name_required", "Enter the employee's full name."));
        await using var connection = await db.OpenAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        if (!await IsActiveRoleAsync(request.RoleId, connection, transaction, cancellationToken))
            return BadRequest(new ApiError("invalid_role", "Select an active role."));
        if (await EmployeeMobileExistsAsync(mobile, null, connection, transaction, cancellationToken))
            return Conflict(new ApiError("duplicate_employee_mobile", "An employee with this mobile number already exists."));

        var employeeSerialNo = await db.ScalarAsync<int>(
            @"SELECT ISNULL(MAX(EmployeeSerialNo),0)+1
              FROM dbo.Users WITH (TABLOCKX,HOLDLOCK)",
            connection: connection, transaction: transaction, cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("The next employee serial number could not be generated.");
        var userId = await db.ScalarAsync<int>(
            @"INSERT INTO dbo.Users(EmployeeSerialNo,MobileNumber,PasswordHash,RoleId,FullName,Email,IsActive)
              VALUES(@SerialNo,@Mobile,@PasswordHash,@RoleId,@FullName,@Email,1);
              SELECT CAST(SCOPE_IDENTITY() AS INT);",
            command =>
            {
                command.Parameters.Add("@SerialNo", SqlDbType.Int).Value = employeeSerialNo;
                command.Parameters.Add("@Mobile", SqlDbType.VarChar, 10).Value = mobile;
                command.Parameters.Add("@PasswordHash", SqlDbType.VarChar, 200).Value = Guid.NewGuid().ToString("N");
                command.Parameters.Add("@RoleId", SqlDbType.Int).Value = request.RoleId;
                command.Parameters.Add("@FullName", SqlDbType.NVarChar, 150).Value = name;
                command.Parameters.Add("@Email", SqlDbType.VarChar, 150).Value = (object?)email ?? DBNull.Value;
            }, connection, transaction, cancellationToken)
            ?? throw new InvalidOperationException("The employee account was not created.");
        var employee = await ReadEmployeeAsync(userId, connection, transaction, cancellationToken)
            ?? throw new InvalidOperationException("The created employee account could not be loaded.");
        await WriteMasterAuditAsync(connection, transaction, "CREATE", "Employee",
            userId.ToString(CultureInfo.InvariantCulture), "Employee account created.", null, employee, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return CreatedAtAction(nameof(EmployeeById), new { employeeId = userId }, employee);
    }

    /// <summary>Updates an employee account and records the change in the audit log.</summary>
    [HttpPut("employees/{employeeId:int}")]
    [ProducesResponseType(typeof(EmployeeManagementDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateEmployee(
        int employeeId,
        UpdateEmployeeRequest request,
        CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(cancellationToken)) return Forbid();

        var mobile = request.MobileNumber.Trim();
        var name = request.FullName.Trim();
        var email = NormalizeOptional(request.Email);
        if (name.Length == 0)
            return BadRequest(new ApiError("employee_name_required", "Enter the employee's full name."));
        await using var connection = await db.OpenAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        var before = await ReadEmployeeAsync(employeeId, connection, transaction, cancellationToken);
        if (before is null) return NotFound();
        if (!await IsActiveRoleAsync(request.RoleId, connection, transaction, cancellationToken))
            return BadRequest(new ApiError("invalid_role", "Select an active role."));
        if (await EmployeeMobileExistsAsync(mobile, employeeId, connection, transaction, cancellationToken))
            return Conflict(new ApiError("duplicate_employee_mobile", "An employee with this mobile number already exists."));

        var affected = await db.ExecuteAsync(
            @"UPDATE dbo.Users
              SET MobileNumber=@Mobile,RoleId=@RoleId,FullName=@FullName,Email=@Email,UpdatedAt=SYSUTCDATETIME()
              WHERE UserId=@UserId",
            command =>
            {
                command.Parameters.Add("@Mobile", SqlDbType.VarChar, 10).Value = mobile;
                command.Parameters.Add("@RoleId", SqlDbType.Int).Value = request.RoleId;
                command.Parameters.Add("@FullName", SqlDbType.NVarChar, 150).Value = name;
                command.Parameters.Add("@Email", SqlDbType.VarChar, 150).Value = (object?)email ?? DBNull.Value;
                command.Parameters.Add("@UserId", SqlDbType.Int).Value = employeeId;
            }, connection, transaction, cancellationToken);
        if (affected != 1) return NotFound();

        var after = await ReadEmployeeAsync(employeeId, connection, transaction, cancellationToken)
            ?? throw new InvalidOperationException("The updated employee account could not be loaded.");
        await WriteMasterAuditAsync(connection, transaction, "UPDATE", "Employee",
            employeeId.ToString(CultureInfo.InvariantCulture), "Employee account updated.", before, after, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Ok(after);
    }

    /// <summary>Deactivates an employee account without deleting receipt history.</summary>
    [HttpPost("employees/{employeeId:int}/deactivate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<IActionResult> DeactivateEmployee(int employeeId, CancellationToken cancellationToken) =>
        SetEmployeeActiveAsync(employeeId, false, cancellationToken);

    /// <summary>Reactivates an employee account.</summary>
    [HttpPost("employees/{employeeId:int}/activate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<IActionResult> ActivateEmployee(int employeeId, CancellationToken cancellationToken) =>
        SetEmployeeActiveAsync(employeeId, true, cancellationToken);

    /// <summary>Returns the current and historical market assignments for an employee.</summary>
    [HttpGet("employees/{employeeId:int}/markets")]
    [ProducesResponseType(typeof(IReadOnlyList<EmployeeMarketAssignmentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> EmployeeMarketAssignments(
        int employeeId,
        CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(cancellationToken)) return Forbid();
        if (await ReadEmployeeAsync(employeeId, cancellationToken: cancellationToken) is null)
            return NotFound();
        return Ok(await ReadEmployeeMarketAssignmentsAsync(employeeId, cancellationToken: cancellationToken));
    }

    /// <summary>
    /// Replaces active market assignments while closing removed rows to preserve assignment history.
    /// </summary>
    [HttpPut("employees/{employeeId:int}/markets")]
    [ProducesResponseType(typeof(IReadOnlyList<EmployeeMarketAssignmentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateEmployeeMarketAssignments(
        int employeeId,
        UpdateEmployeeMarketAssignmentsRequest request,
        CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(cancellationToken)) return Forbid();
        var requested = request.Assignments;
        if (requested.Count > 100 ||
            requested.Any(item => item.MarketId <= 0) ||
            requested.Select(item => item.MarketId).Distinct().Count() != requested.Count)
            return BadRequest(new ApiError("invalid_market_assignments",
                "Assignments must contain unique positive market IDs, with no more than 100 markets."));
        if (requested.Count > 0 && requested.Count(item => item.IsPrimary) != 1)
            return BadRequest(new ApiError("primary_market_required",
                "Select exactly one primary market when assigning markets."));

        await using var connection = await db.OpenAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        var employee = await ReadEmployeeAsync(employeeId, connection, transaction, cancellationToken);
        if (employee is null) return NotFound();

        if (requested.Count > 0)
        {
            var marketParameters = requested.Select((item, index) => $"@Market{index}").ToArray();
            var marketIds = string.Join(",", marketParameters);
            var activeMarketCount = await db.ScalarAsync<int>(
                $"SELECT COUNT(*) FROM dbo.Markets WHERE IsActive=1 AND MarketId IN ({marketIds})",
                command =>
                {
                    for (var index = 0; index < requested.Count; index++)
                    {
                        command.Parameters.Add(marketParameters[index], SqlDbType.Int).Value =
                            requested[index].MarketId;
                    }
                }, connection, transaction, cancellationToken);
            if (activeMarketCount.GetValueOrDefault() != requested.Count)
                return BadRequest(new ApiError("invalid_market_assignments",
                    "Every assigned market must exist and be active."));
        }

        var before = await ReadEmployeeMarketAssignmentsAsync(
            employeeId, connection, transaction, cancellationToken);
        var beforeByMarket = before.Where(item => item.IsActive)
            .GroupBy(item => item.MarketId)
            .ToDictionary(group => group.Key, group => group.First());
        var requestedByMarket = requested.ToDictionary(item => item.MarketId);
        var changed = false;
        var existingPrimary = beforeByMarket.Values.FirstOrDefault(item => item.IsPrimary);
        var requestedPrimary = requested.FirstOrDefault(item => item.IsPrimary)?.MarketId;
        if (existingPrimary is not null && existingPrimary.MarketId != requestedPrimary)
        {
            await db.ExecuteAsync(
                @"UPDATE dbo.EmployeeMarketAssignment
                  SET IsPrimary=0,UpdatedAt=SYSUTCDATETIME()
                  WHERE UserId=@UserId AND IsActive=1 AND IsPrimary=1",
                command => command.Parameters.Add("@UserId", SqlDbType.Int).Value = employeeId,
                connection, transaction, cancellationToken);
            changed = true;
        }

        foreach (var existing in beforeByMarket.Values)
        {
            if (requestedByMarket.ContainsKey(existing.MarketId)) continue;
            await db.ExecuteAsync(
                @"UPDATE dbo.EmployeeMarketAssignment
                  SET IsActive=0,AssignedTo=CAST(SYSUTCDATETIME() AS DATE),UpdatedAt=SYSUTCDATETIME()
                  WHERE UserId=@UserId AND MarketId=@MarketId AND IsActive=1",
                command =>
                {
                    command.Parameters.Add("@UserId", SqlDbType.Int).Value = employeeId;
                    command.Parameters.Add("@MarketId", SqlDbType.Int).Value = existing.MarketId;
                }, connection, transaction, cancellationToken);
            changed = true;
        }

        foreach (var assignment in requested)
        {
            if (beforeByMarket.TryGetValue(assignment.MarketId, out var existing))
            {
                if (existing.IsPrimary == assignment.IsPrimary) continue;
                await db.ExecuteAsync(
                    @"UPDATE dbo.EmployeeMarketAssignment
                      SET IsPrimary=@IsPrimary,UpdatedAt=SYSUTCDATETIME()
                      WHERE UserId=@UserId AND MarketId=@MarketId AND IsActive=1",
                    command =>
                    {
                        command.Parameters.Add("@UserId", SqlDbType.Int).Value = employeeId;
                        command.Parameters.Add("@MarketId", SqlDbType.Int).Value = assignment.MarketId;
                        command.Parameters.Add("@IsPrimary", SqlDbType.Bit).Value = assignment.IsPrimary;
                    }, connection, transaction, cancellationToken);
                changed = true;
                continue;
            }

            await db.ExecuteAsync(
                @"INSERT INTO dbo.EmployeeMarketAssignment
                  (UserId,MarketId,AssignedFrom,AssignedTo,IsPrimary,IsActive,CreatedAt,UpdatedAt)
                  VALUES(@UserId,@MarketId,CAST(SYSUTCDATETIME() AS DATE),NULL,@IsPrimary,1,
                         SYSUTCDATETIME(),SYSUTCDATETIME())",
                command =>
                {
                    command.Parameters.Add("@UserId", SqlDbType.Int).Value = employeeId;
                    command.Parameters.Add("@MarketId", SqlDbType.Int).Value = assignment.MarketId;
                    command.Parameters.Add("@IsPrimary", SqlDbType.Bit).Value = assignment.IsPrimary;
                }, connection, transaction, cancellationToken);
            changed = true;
        }

        var after = await ReadEmployeeMarketAssignmentsAsync(
            employeeId, connection, transaction, cancellationToken);
        if (changed)
        {
            await WriteMasterAuditAsync(connection, transaction, "UPDATE", "EmployeeMarketAssignment",
                employeeId.ToString(CultureInfo.InvariantCulture),
                "Employee market assignments updated.", before, after, cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
        return Ok(after);
    }

    private async Task<CustomerDto?> ReadCustomerAsync(
        int customerId,
        SqlConnection? connection = null,
        SqlTransaction? transaction = null,
        CancellationToken cancellationToken = default)
    {
        var rows = await db.QueryAsync<CustomerDto>(
            @"SELECT CustomerId,FullName,MobileNumber,Email FROM dbo.Customers WHERE CustomerId=@CustomerId",
            reader => new CustomerDto(reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetString(3)),
            command => command.Parameters.Add("@CustomerId", SqlDbType.Int).Value = customerId,
            connection, transaction, cancellationToken);
        return rows.SingleOrDefault();
    }

    private async Task<bool> CustomerMobileExistsAsync(
        string mobile,
        int? exceptCustomerId,
        SqlConnection connection,
        SqlTransaction transaction,
        CancellationToken cancellationToken)
    {
        var count = await db.ScalarAsync<int>(
            @"SELECT COUNT(*) FROM dbo.Customers WITH (UPDLOCK,HOLDLOCK)
              WHERE MobileNumber=@Mobile AND (@ExceptCustomerId IS NULL OR CustomerId<>@ExceptCustomerId)",
            command =>
            {
                command.Parameters.Add("@Mobile", SqlDbType.VarChar, 10).Value = mobile;
                command.Parameters.Add("@ExceptCustomerId", SqlDbType.Int).Value =
                    exceptCustomerId.HasValue ? exceptCustomerId.Value : DBNull.Value;
            }, connection, transaction, cancellationToken);
        return count.GetValueOrDefault() > 0;
    }

    private static void BindCustomerSearch(SqlCommand command, string? term) =>
        command.Parameters.Add("@Search", SqlDbType.NVarChar, 152).Value = (object?)term ?? DBNull.Value;

    private static void BindCustomerValues(SqlCommand command, string mobile, string fullName, string? email)
    {
        command.Parameters.Add("@Mobile", SqlDbType.VarChar, 10).Value = mobile;
        command.Parameters.Add("@FullName", SqlDbType.NVarChar, 150).Value = fullName;
        command.Parameters.Add("@Email", SqlDbType.VarChar, 150).Value = (object?)email ?? DBNull.Value;
    }

    private async Task<bool> CanManageAsync(CancellationToken cancellationToken) =>
        AccessService.Role(User) is "SuperAdmin" or "Admin" &&
        await access.HasPermissionAsync(User, "Master.View", cancellationToken);

    private async Task<MarketDto?> ReadMarketAsync(
        int marketId,
        SqlConnection? connection = null,
        SqlTransaction? transaction = null,
        CancellationToken cancellationToken = default)
    {
        var rows = await db.QueryAsync<MarketDto>(
            @"SELECT MarketId,MarketCode,MarketName,MarketNameMr,Address,Ward,IsActive
              FROM dbo.Markets WHERE MarketId=@MarketId",
            reader => new MarketDto(reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetString(3),
                reader.IsDBNull(4) ? null : reader.GetString(4),
                reader.IsDBNull(5) ? null : reader.GetString(5), reader.GetBoolean(6)),
            command => command.Parameters.Add("@MarketId", SqlDbType.Int).Value = marketId,
            connection, transaction, cancellationToken);
        return rows.SingleOrDefault();
    }

    private async Task<bool> MarketCodeExistsAsync(
        string code,
        int? exceptMarketId,
        SqlConnection connection,
        SqlTransaction transaction,
        CancellationToken cancellationToken)
    {
        var count = await db.ScalarAsync<int>(
            @"SELECT COUNT(*) FROM dbo.Markets WITH (UPDLOCK,HOLDLOCK)
              WHERE MarketCode=@Code AND (@ExceptMarketId IS NULL OR MarketId<>@ExceptMarketId)",
            command =>
            {
                command.Parameters.Add("@Code", SqlDbType.VarChar, 10).Value = code;
                command.Parameters.Add("@ExceptMarketId", SqlDbType.Int).Value =
                    exceptMarketId.HasValue ? exceptMarketId.Value : DBNull.Value;
            }, connection, transaction, cancellationToken);
        return count.GetValueOrDefault() > 0;
    }

    private static void BindMarketValues(
        SqlCommand command,
        string code,
        string name,
        string? nameMr,
        string? address,
        string? ward)
    {
        command.Parameters.Add("@Code", SqlDbType.VarChar, 10).Value = code;
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 150).Value = name;
        command.Parameters.Add("@NameMr", SqlDbType.NVarChar, 150).Value = (object?)nameMr ?? DBNull.Value;
        command.Parameters.Add("@Address", SqlDbType.NVarChar, 300).Value = (object?)address ?? DBNull.Value;
        command.Parameters.Add("@Ward", SqlDbType.NVarChar, 50).Value = (object?)ward ?? DBNull.Value;
    }

    private async Task<EmployeeManagementDto?> ReadEmployeeAsync(
        int userId,
        SqlConnection? connection = null,
        SqlTransaction? transaction = null,
        CancellationToken cancellationToken = default)
    {
        var rows = await db.QueryAsync<EmployeeManagementDto>(
            @"SELECT u.UserId,u.EmployeeSerialNo,u.FullName,u.MobileNumber,u.Email,u.RoleId,r.RoleName,u.IsActive
              FROM dbo.Users u INNER JOIN dbo.Roles r ON r.RoleId=u.RoleId
              WHERE u.UserId=@UserId",
            reader => new EmployeeManagementDto(reader.GetInt32(0), reader.GetInt32(1),
                reader.GetString(2), reader.GetString(3), reader.IsDBNull(4) ? null : reader.GetString(4),
                reader.GetInt32(5), reader.GetString(6), reader.GetBoolean(7)),
            command => command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId,
            connection, transaction, cancellationToken);
        return rows.SingleOrDefault();
    }

    private Task<List<EmployeeMarketAssignmentDto>> ReadEmployeeMarketAssignmentsAsync(
        int userId,
        SqlConnection? connection = null,
        SqlTransaction? transaction = null,
        CancellationToken cancellationToken = default) =>
        db.QueryAsync<EmployeeMarketAssignmentDto>(
            @"SELECT ema.MarketId,m.MarketName,ema.IsPrimary,ema.IsActive,ema.AssignedFrom,ema.AssignedTo
              FROM dbo.EmployeeMarketAssignment ema
              INNER JOIN dbo.Markets m ON m.MarketId=ema.MarketId
              WHERE ema.UserId=@UserId
              ORDER BY ema.IsActive DESC,m.MarketName,ema.AssignedFrom DESC",
            reader => new EmployeeMarketAssignmentDto(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetBoolean(2),
                reader.GetBoolean(3),
                DateOnly.FromDateTime(reader.GetDateTime(4)),
                reader.IsDBNull(5) ? null : DateOnly.FromDateTime(reader.GetDateTime(5))),
            command => command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId,
            connection, transaction, cancellationToken);

    private async Task<bool> IsActiveRoleAsync(
        int roleId,
        SqlConnection connection,
        SqlTransaction transaction,
        CancellationToken cancellationToken)
    {
        var count = await db.ScalarAsync<int>(
            "SELECT COUNT(*) FROM dbo.Roles WHERE RoleId=@RoleId AND IsActive=1",
            command => command.Parameters.Add("@RoleId", SqlDbType.Int).Value = roleId,
            connection, transaction, cancellationToken);
        return count.GetValueOrDefault() == 1;
    }

    private async Task<bool> EmployeeMobileExistsAsync(
        string mobile,
        int? exceptUserId,
        SqlConnection connection,
        SqlTransaction transaction,
        CancellationToken cancellationToken)
    {
        var count = await db.ScalarAsync<int>(
            @"SELECT COUNT(*) FROM dbo.Users WITH (UPDLOCK,HOLDLOCK)
              WHERE MobileNumber=@Mobile AND (@ExceptUserId IS NULL OR UserId<>@ExceptUserId)",
            command =>
            {
                command.Parameters.Add("@Mobile", SqlDbType.VarChar, 10).Value = mobile;
                command.Parameters.Add("@ExceptUserId", SqlDbType.Int).Value =
                    exceptUserId.HasValue ? exceptUserId.Value : DBNull.Value;
            }, connection, transaction, cancellationToken);
        return count.GetValueOrDefault() > 0;
    }

    private static void BindEmployeeSearch(SqlCommand command, string? term)
    {
        command.Parameters.Add("@Search", SqlDbType.NVarChar, 152).Value = (object?)term ?? DBNull.Value;
    }

    private async Task<IActionResult> SetEmployeeActiveAsync(
        int userId,
        bool isActive,
        CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(cancellationToken)) return Forbid();

        await using var connection = await db.OpenAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        var before = await ReadEmployeeAsync(userId, connection, transaction, cancellationToken);
        if (before is null) return NotFound();
        if (before.IsActive == isActive)
        {
            await transaction.CommitAsync(cancellationToken);
            return NoContent();
        }

        var after = before with { IsActive = isActive };
        var affected = await db.ExecuteAsync(
            "UPDATE dbo.Users SET IsActive=@IsActive,UpdatedAt=SYSUTCDATETIME() WHERE UserId=@UserId",
            command =>
            {
                command.Parameters.Add("@IsActive", SqlDbType.Bit).Value = isActive;
                command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
            }, connection, transaction, cancellationToken);
        if (affected != 1) return NotFound();
        var action = isActive ? "ACTIVATE" : "DEACTIVATE";
        var description = isActive ? "Employee account activated." : "Employee account deactivated.";
        await WriteMasterAuditAsync(connection, transaction, action, "Employee",
            userId.ToString(CultureInfo.InvariantCulture), description, before, after, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return NoContent();
    }

    private async Task WriteMasterAuditAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        string action,
        string entityType,
        string entityId,
        string description,
        object? before,
        object? after,
        CancellationToken cancellationToken)
    {
        await db.ExecuteAsync(
            @"INSERT INTO dbo.AuditLogs(UserId,EmployeeId,UserNameSnapshot,UserRoleSnapshot,ModuleName,
              PageName,Action,EntityType,EntityId,Description,Success,IPAddress,DeviceInfo,BeforeJson,AfterJson)
              SELECT @UserId,u.EmployeeSerialNo,u.FullName,r.RoleName,N'Masters',N'API',
                     @Action,@EntityType,@EntityId,@Description,1,@Ip,@Device,@BeforeJson,@AfterJson
              FROM dbo.Users u INNER JOIN dbo.Roles r ON r.RoleId=u.RoleId WHERE u.UserId=@UserId",
            command =>
            {
                command.Parameters.Add("@UserId", SqlDbType.Int).Value = AccessService.UserId(User);
                command.Parameters.Add("@Action", SqlDbType.VarChar, 50).Value = action;
                command.Parameters.Add("@EntityType", SqlDbType.VarChar, 50).Value = entityType;
                command.Parameters.Add("@EntityId", SqlDbType.VarChar, 50).Value = entityId;
                command.Parameters.Add("@Description", SqlDbType.NVarChar, 1000).Value = description;
                command.Parameters.Add("@Ip", SqlDbType.VarChar, 45).Value =
                    (object?)HttpContext.Connection.RemoteIpAddress?.ToString() ?? DBNull.Value;
                command.Parameters.Add("@Device", SqlDbType.NVarChar, 500).Value =
                    (object?)Request.Headers.UserAgent.ToString() ?? DBNull.Value;
                command.Parameters.Add("@BeforeJson", SqlDbType.NVarChar, -1).Value =
                    before is null ? DBNull.Value : JsonSerializer.Serialize(before);
                command.Parameters.Add("@AfterJson", SqlDbType.NVarChar, -1).Value = JsonSerializer.Serialize(after);
            }, connection, transaction, cancellationToken);
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed record GstConfigurationDto(int ConfigId, int? MarketId, decimal CgstPercent,
    decimal SgstPercent, decimal ParvanaFeeAmount, DateOnly EffectiveFrom, DateOnly? EffectiveTo);
public sealed record NamedMasterDto(int Id, string Name, string? NameMr, bool IsActive);
public sealed record IdNameDto(int Id, string Name);
public sealed record RoleDto(int RoleId, string RoleName, bool IsActive);
public sealed record EmployeeDto(int UserId, int EmployeeSerialNo, string FullName, string MobileNumber,
    string? Email, string RoleName, bool IsActive);
