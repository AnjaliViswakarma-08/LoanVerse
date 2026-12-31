using FluentValidation;
using LoanVerse.DTOs.Admin;
using LoanVerse.DTOs.LoanOfficer;
using LoanVerse.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoanVerse.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly IAdminService _adminService;
    private readonly IValidator<CreateEmployeeDto> _createEmployeeValidator;
    private readonly IValidator<UpdateEmployeeDto> _updateEmployeeValidator;
    private readonly IValidator<UpdateEmployeeStatusDto> _updateStatusValidator;
    private readonly IValidator<AssignOfficerDto> _assignOfficerValidator;

    public AdminController(
        IAdminService adminService,
        IValidator<CreateEmployeeDto> createEmployeeValidator,
        IValidator<UpdateEmployeeDto> updateEmployeeValidator,
        IValidator<UpdateEmployeeStatusDto> updateStatusValidator,
        IValidator<AssignOfficerDto> assignOfficerValidator)
    {
        _adminService = adminService;
        _createEmployeeValidator = createEmployeeValidator;
        _updateEmployeeValidator = updateEmployeeValidator;
        _updateStatusValidator = updateStatusValidator;
        _assignOfficerValidator = assignOfficerValidator;
    }

    // GET: api/admin/dashboard
    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard()
    {
        var dashboard = await _adminService.GetDashboardAsync();
        return Ok(dashboard);
    }

    // GET: api/admin/employees?role=LoanOfficer
    [HttpGet("employees")]
    public async Task<IActionResult> GetAllEmployees([FromQuery] string? role)
    {
        var employees = await _adminService.GetAllEmployeesAsync(role);
        return Ok(employees);
    }

    // GET: api/admin/employees/{id}
    [HttpGet("employees/{id:int}")]
    public async Task<IActionResult> GetEmployeeById(int id)
    {
        if (id <= 0)
        {
            return BadRequest(new { message = "Employee ID must be greater than zero." });
        }

        var employee = await _adminService.GetEmployeeByIdAsync(id);
        if (employee is null)
        {
            return NotFound(new { message = $"Employee with ID {id} was not found." });
        }

        return Ok(employee);
    }

    // POST: api/admin/employees
    [HttpPost("employees")]
    public async Task<IActionResult> CreateEmployee(
        [FromBody] CreateEmployeeDto request)
    {
        var validationResult = await _createEmployeeValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            return ValidationErrorResponse(validationResult);
        }

        try
        {
            var created = await _adminService.CreateEmployeeAsync(request);

            return CreatedAtAction(
                nameof(GetEmployeeById),
                new { id = created.EmployeeId },
                created);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    // PUT: api/admin/employees/{id}
    [HttpPut("employees/{id:int}")]
    public async Task<IActionResult> UpdateEmployee(
        int id,
        [FromBody] UpdateEmployeeDto request)
    {
        if (id <= 0)
        {
            return BadRequest(new { message = "Employee ID must be greater than zero." });
        }

        var validationResult = await _updateEmployeeValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            return ValidationErrorResponse(validationResult);
        }

        try
        {
            var updated = await _adminService.UpdateEmployeeAsync(id, request);
            if (updated is null)
            {
                return NotFound(new { message = $"Employee with ID {id} was not found." });
            }

            return Ok(updated);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    // PATCH: api/admin/employees/{id}/status
    [HttpPatch("employees/{id:int}/status")]
    public async Task<IActionResult> UpdateEmployeeStatus(
        int id,
        [FromBody] UpdateEmployeeStatusDto request)
    {
        if (id <= 0)
        {
            return BadRequest(new { message = "Employee ID must be greater than zero." });
        }

        var validationResult = await _updateStatusValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            return ValidationErrorResponse(validationResult);
        }

        var updated = await _adminService.UpdateEmployeeStatusAsync(id, request);
        if (updated is null)
        {
            return NotFound(new { message = $"Employee with ID {id} was not found." });
        }

        return Ok(updated);
    }

    // GET: api/admin/applications?status=Submitted
    [HttpGet("applications")]
    public async Task<IActionResult> GetAllApplications([FromQuery] string? status)
    {
        var applications = await _adminService.GetAllApplicationsAsync(status);
        return Ok(applications);
    }

    // GET: api/admin/applications/pending
    [HttpGet("applications/pending")]
    public async Task<IActionResult> GetPendingApprovalApplications()
    {
        var applications = await _adminService.GetPendingApprovalApplicationsAsync();
        return Ok(applications);
    }

    // PATCH: api/admin/applications/{id}/assign-officer
    [HttpPatch("applications/{id:int}/assign-officer")]
    public async Task<IActionResult> AssignOfficer(
        int id,
        [FromBody] AssignOfficerDto request)
    {
        if (id <= 0)
        {
            return BadRequest(new { message = "Application ID must be greater than zero." });
        }

        var validationResult = await _assignOfficerValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            return ValidationErrorResponse(validationResult);
        }

        try
        {
            var updated = await _adminService.AssignOfficerAsync(id, request);
            return Ok(updated);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    private IActionResult ValidationErrorResponse(
        FluentValidation.Results.ValidationResult validationResult)
    {
        return BadRequest(new
        {
            errors = validationResult.Errors.Select(e => new
            {
                field = e.PropertyName,
                message = e.ErrorMessage
            })
        });
    }
}
