using System.Security.Claims;
using FluentValidation;
using LoanVerse.DTOs.LoanApplication;
using LoanVerse.Helpers;
using LoanVerse.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoanVerse.Controllers;

[ApiController]
[Route("api/[controller]")]
public class LoanApplicationController : ControllerBase
{
    private readonly ILoanApplicationService _loanApplicationService;
    private readonly IValidator<CreateLoanApplicationDto> _createValidator;
    private readonly IValidator<UpdateLoanApplicationDto> _updateValidator;
    private readonly IValidator<CalculateEmiRequestDto> _emiValidator;

    public LoanApplicationController(
        ILoanApplicationService loanApplicationService,
        IValidator<CreateLoanApplicationDto> createValidator,
        IValidator<UpdateLoanApplicationDto> updateValidator,
        IValidator<CalculateEmiRequestDto> emiValidator)
    {
        _loanApplicationService = loanApplicationService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _emiValidator = emiValidator;
    }

    // POST: api/loanapplication
    [Authorize(Roles = "Customer")]
    [HttpPost]
    public async Task<IActionResult> SubmitApplication(
        [FromBody] CreateLoanApplicationDto request)
    {
        var validationResult = await _createValidator.ValidateAsync(request);

        if (!validationResult.IsValid)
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

        if (User.IsCustomerMismatch(request.CustomerId))
        {
            return Forbid();
        }

        try
        {
            var created = await _loanApplicationService.SubmitApplicationAsync(request);

            return CreatedAtAction(
                nameof(GetApplicationById),
                new { id = created.ApplicationId },
                created);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    // GET: api/loanapplication
    [Authorize(Roles = "Admin,LoanOfficer")]
    [HttpGet]
    public async Task<IActionResult> GetAllApplications()
    {
        var applications = await _loanApplicationService.GetAllApplicationsAsync();

        if (User.IsInRole("LoanOfficer"))
        {
            var officerId = User.GetEmployeeId();
            if (!officerId.HasValue)
            {
                return Forbid();
            }

            applications = applications
                .Where(a => a.AssignedOfficerId == officerId.Value)
                .ToList();
        }

        return Ok(applications);
    }

    // GET: api/loanapplication/{id}
    [Authorize]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetApplicationById(int id)
    {
        if (id <= 0)
        {
            return BadRequest(new
            {
                message = "Application ID must be greater than zero."
            });
        }

        var application = await _loanApplicationService.GetApplicationByIdAsync(id);

        if (application is null)
        {
            return NotFound(new
            {
                message = $"Loan application with ID {id} was not found."
            });
        }

        if (User.IsCustomerMismatch(application.CustomerId))
        {
            return Forbid();
        }

        if (User.IsInRole("LoanOfficer") &&
            (!application.AssignedOfficerId.HasValue || User.IsOfficerMismatch(application.AssignedOfficerId.Value)))
        {
            return Forbid();
        }

        return Ok(application);
    }

    // GET: api/loanapplication/customer/{customerId}
    [Authorize(Roles = "Customer,Admin,LoanOfficer")]
    [HttpGet("customer/{customerId:int}")]
    public async Task<IActionResult> GetApplicationsByCustomer(int customerId)
    {
        if (customerId <= 0)
        {
            return BadRequest(new
            {
                message = "Customer ID must be greater than zero."
            });
        }

        if (User.IsInRole("Customer") &&
            User.FindFirstValue("customerId") != customerId.ToString())
        {
            return Forbid();
        }

        try
        {
            var applications = await _loanApplicationService
                .GetApplicationsByCustomerIdAsync(customerId);

            if (User.IsInRole("LoanOfficer"))
            {
                var officerId = User.GetEmployeeId();
                if (!officerId.HasValue)
                {
                    return Forbid();
                }

                applications = applications
                    .Where(a => a.AssignedOfficerId == officerId.Value)
                    .ToList();

                if (applications.Count == 0)
                {
                    return Forbid();
                }
            }

            return Ok(applications);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    // PUT: api/loanapplication/{id}
    [Authorize(Roles = "Customer")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateApplication(
        int id,
        [FromBody] UpdateLoanApplicationDto request)
    {
        if (id <= 0)
        {
            return BadRequest(new
            {
                message = "Application ID must be greater than zero."
            });
        }

        var validationResult = await _updateValidator.ValidateAsync(request);

        if (!validationResult.IsValid)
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

        var existing = await _loanApplicationService.GetApplicationByIdAsync(id);
        if (existing is null)
        {
            return NotFound(new
            {
                message = $"Loan application with ID {id} was not found."
            });
        }

        if (User.IsCustomerMismatch(existing.CustomerId))
        {
            return Forbid();
        }

        try
        {
            var updated = await _loanApplicationService.UpdateApplicationAsync(id, request);

            if (updated is null)
            {
                return NotFound(new
                {
                    message = $"Loan application with ID {id} was not found."
                });
            }

            return Ok(updated);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    // PATCH: api/loanapplication/{id}/cancel
    [Authorize(Roles = "Customer")]
    [HttpPatch("{id:int}/cancel")]
    public async Task<IActionResult> CancelApplication(int id)
    {
        if (id <= 0)
        {
            return BadRequest(new
            {
                message = "Application ID must be greater than zero."
            });
        }

        var existing = await _loanApplicationService.GetApplicationByIdAsync(id);
        if (existing is null)
        {
            return NotFound(new
            {
                message = $"Loan application with ID {id} was not found."
            });
        }

        if (User.IsCustomerMismatch(existing.CustomerId))
        {
            return Forbid();
        }

        try
        {
            var cancelled = await _loanApplicationService.CancelApplicationAsync(id);

            if (cancelled is null)
            {
                return NotFound(new
                {
                    message = $"Loan application with ID {id} was not found."
                });
            }

            return Ok(cancelled);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    // GET: api/loanapplication/{id}/status
    [Authorize]
    [HttpGet("{id:int}/status")]
    public async Task<IActionResult> GetApplicationStatus(int id)
    {
        if (id <= 0)
        {
            return BadRequest(new
            {
                message = "Application ID must be greater than zero."
            });
        }

        var status = await _loanApplicationService.GetApplicationStatusAsync(id);

        if (status is null)
        {
            return NotFound(new
            {
                message = $"Loan application with ID {id} was not found."
            });
        }

        if (User.IsCustomerMismatch(status.CustomerId))
        {
            return Forbid();
        }

        if (User.IsInRole("LoanOfficer") &&
            (!status.AssignedOfficerId.HasValue || User.IsOfficerMismatch(status.AssignedOfficerId.Value)))
        {
            return Forbid();
        }

        return Ok(status);
    }

    // POST: api/loanapplication/calculate-emi
    [AllowAnonymous]
    [HttpPost("calculate-emi")]
    public async Task<IActionResult> CalculateEmi(
        [FromBody] CalculateEmiRequestDto request)
    {
        var validationResult = await _emiValidator.ValidateAsync(request);

        if (!validationResult.IsValid)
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

        var result = _loanApplicationService.CalculateEmi(request);
        return Ok(result);
    }
}
