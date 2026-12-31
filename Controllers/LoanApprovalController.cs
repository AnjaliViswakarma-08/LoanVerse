using FluentValidation;
using LoanVerse.DTOs.LoanApproval;
using LoanVerse.Helpers;
using LoanVerse.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoanVerse.Controllers;

[ApiController]
[Route("api/[controller]")]
public class LoanApprovalController : ControllerBase
{
    private readonly ILoanApprovalService _loanApprovalService;
    private readonly IValidator<ApproveLoanDto> _approveValidator;
    private readonly IValidator<RejectLoanDto> _rejectValidator;
    private readonly IValidator<CustomerDecisionDto> _decisionValidator;

    public LoanApprovalController(
        ILoanApprovalService loanApprovalService,
        IValidator<ApproveLoanDto> approveValidator,
        IValidator<RejectLoanDto> rejectValidator,
        IValidator<CustomerDecisionDto> decisionValidator)
    {
        _loanApprovalService = loanApprovalService;
        _approveValidator = approveValidator;
        _rejectValidator = rejectValidator;
        _decisionValidator = decisionValidator;
    }

    // POST: api/loanapproval/{applicationId}/approve
    [Authorize(Roles = "Admin")]
    [HttpPost("{applicationId:int}/approve")]
    public async Task<IActionResult> ApproveApplication(
        int applicationId,
        [FromBody] ApproveLoanDto request)
    {
        if (applicationId <= 0)
        {
            return BadRequest(new { message = "Application ID must be greater than zero." });
        }

        var validationResult = await _approveValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            return ValidationErrorResponse(validationResult);
        }

        try
        {
            var result = await _loanApprovalService.ApproveApplicationAsync(applicationId, request);
            return Ok(result);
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

    // POST: api/loanapproval/{applicationId}/reject
    [Authorize(Roles = "Admin")]
    [HttpPost("{applicationId:int}/reject")]
    public async Task<IActionResult> RejectApplication(
        int applicationId,
        [FromBody] RejectLoanDto request)
    {
        if (applicationId <= 0)
        {
            return BadRequest(new { message = "Application ID must be greater than zero." });
        }

        var validationResult = await _rejectValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            return ValidationErrorResponse(validationResult);
        }

        try
        {
            var result = await _loanApprovalService.RejectApplicationAsync(applicationId, request);
            return Ok(result);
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

    // GET: api/loanapproval/{applicationId}
    [Authorize]
    [HttpGet("{applicationId:int}")]
    public async Task<IActionResult> GetApprovalDetails(int applicationId)
    {
        if (applicationId <= 0)
        {
            return BadRequest(new { message = "Application ID must be greater than zero." });
        }

        var result = await _loanApprovalService.GetApprovalDetailsAsync(applicationId);
        if (result is null)
        {
            return NotFound(new { message = $"Loan application with ID {applicationId} was not found." });
        }

        if (User.IsCustomerMismatch(result.CustomerId))
        {
            return Forbid();
        }

        return Ok(result);
    }

    // POST: api/loanapproval/{applicationId}/customer-decision
    [Authorize(Roles = "Customer")]
    [HttpPost("{applicationId:int}/customer-decision")]
    public async Task<IActionResult> SubmitCustomerDecision(
        int applicationId,
        [FromBody] CustomerDecisionDto request)
    {
        if (applicationId <= 0)
        {
            return BadRequest(new { message = "Application ID must be greater than zero." });
        }

        var validationResult = await _decisionValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            return ValidationErrorResponse(validationResult);
        }

        var existing = await _loanApprovalService.GetApprovalDetailsAsync(applicationId);
        if (existing is null)
        {
            return NotFound(new { message = $"Loan application with ID {applicationId} was not found." });
        }

        if (User.IsCustomerMismatch(existing.CustomerId))
        {
            return Forbid();
        }

        try
        {
            var result = await _loanApprovalService.SubmitCustomerDecisionAsync(applicationId, request);
            return Ok(result);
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
