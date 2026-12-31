using FluentValidation;
using LoanVerse.DTOs.Repayment;
using LoanVerse.Helpers;
using LoanVerse.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoanVerse.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RepaymentController : ControllerBase
{
    private readonly IRepaymentService _repaymentService;
    private readonly ILoanApplicationService _loanApplicationService;
    private readonly IValidator<RecordRepaymentDto> _validator;

    public RepaymentController(
        IRepaymentService repaymentService,
        ILoanApplicationService loanApplicationService,
        IValidator<RecordRepaymentDto> validator)
    {
        _repaymentService = repaymentService;
        _loanApplicationService = loanApplicationService;
        _validator = validator;
    }

    // GET: api/repayment/{applicationId}/schedule
    [Authorize]
    [HttpGet("{applicationId:int}/schedule")]
    public async Task<IActionResult> GetEmiSchedule(int applicationId)
    {
        if (applicationId <= 0)
        {
            return BadRequest(new { message = "Application ID must be greater than zero." });
        }

        if (!await CanAccessApplicationAsync(applicationId))
        {
            return Forbid();
        }

        try
        {
            var schedule = await _repaymentService.GetEmiScheduleAsync(applicationId);
            return Ok(schedule);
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

    // GET: api/repayment/{applicationId}/history
    [Authorize]
    [HttpGet("{applicationId:int}/history")]
    public async Task<IActionResult> GetRepaymentHistory(int applicationId)
    {
        if (applicationId <= 0)
        {
            return BadRequest(new { message = "Application ID must be greater than zero." });
        }

        if (!await CanAccessApplicationAsync(applicationId))
        {
            return Forbid();
        }

        try
        {
            var history = await _repaymentService.GetRepaymentHistoryAsync(applicationId);
            return Ok(history);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    // POST: api/repayment
    [Authorize(Roles = "Customer")]
    [HttpPost]
    public async Task<IActionResult> RecordRepayment(
        [FromBody] RecordRepaymentDto request)
    {
        var validationResult = await _validator.ValidateAsync(request);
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

        if (!await CanAccessApplicationAsync(request.ApplicationId))
        {
            return Forbid();
        }

        try
        {
            var result = await _repaymentService.RecordRepaymentAsync(request);

            return CreatedAtAction(
                nameof(GetRepaymentById),
                new { repaymentId = result.RepaymentId },
                result);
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

    // GET: api/repayment/{applicationId}/outstanding
    [Authorize]
    [HttpGet("{applicationId:int}/outstanding")]
    public async Task<IActionResult> GetOutstandingBalance(int applicationId)
    {
        if (applicationId <= 0)
        {
            return BadRequest(new { message = "Application ID must be greater than zero." });
        }

        if (!await CanAccessApplicationAsync(applicationId))
        {
            return Forbid();
        }

        try
        {
            var summary = await _repaymentService.GetOutstandingBalanceAsync(applicationId);
            return Ok(summary);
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

    // GET: api/repayment/overdue
    [Authorize(Roles = "Admin,LoanOfficer")]
    [HttpGet("overdue")]
    public async Task<IActionResult> GetOverdueRepayments()
    {
        var overdue = await _repaymentService.GetOverdueRepaymentsAsync();
        return Ok(overdue);
    }

    // GET: api/repayment/{repaymentId}
    [Authorize]
    [HttpGet("{repaymentId:int}")]
    public async Task<IActionResult> GetRepaymentById(int repaymentId)
    {
        if (repaymentId <= 0)
        {
            return BadRequest(new { message = "Repayment ID must be greater than zero." });
        }

        var repayment = await _repaymentService.GetRepaymentByIdAsync(repaymentId);
        if (repayment is null)
        {
            return NotFound(new { message = $"Repayment with ID {repaymentId} was not found." });
        }

        if (!await CanAccessApplicationAsync(repayment.ApplicationId))
        {
            return Forbid();
        }

        return Ok(repayment);
    }

    private async Task<bool> CanAccessApplicationAsync(int applicationId)
    {
        if (!User.IsInRole("Customer"))
        {
            return true;
        }

        var app = await _loanApplicationService.GetApplicationByIdAsync(applicationId);
        if (app is null)
        {
            // Let downstream action return 404 Not Found.
            return true;
        }

        return !User.IsCustomerMismatch(app.CustomerId);
    }
}
