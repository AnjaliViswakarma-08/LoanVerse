using System.Security.Claims;
using FluentValidation;
using LoanVerse.DTOs.LoanOfficer;
using LoanVerse.Helpers;
using LoanVerse.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoanVerse.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "LoanOfficer,Admin")]
public class LoanOfficerController : ControllerBase
{
    private readonly ILoanOfficerService _loanOfficerService;
    private readonly IValidator<UpdateOfficerStatusDto> _statusValidator;
    private readonly IValidator<AssignOfficerDto> _assignValidator;
    private readonly IValidator<SubmitReviewDto> _reviewValidator;
    private readonly IValidator<VerifyKycDto> _kycValidator;
    private readonly IValidator<CheckCibilDto> _cibilValidator;
    private readonly IValidator<SubmitRecommendationDto> _recommendationValidator;

    public LoanOfficerController(
        ILoanOfficerService loanOfficerService,
        IValidator<UpdateOfficerStatusDto> statusValidator,
        IValidator<AssignOfficerDto> assignValidator,
        IValidator<SubmitReviewDto> reviewValidator,
        IValidator<VerifyKycDto> kycValidator,
        IValidator<CheckCibilDto> cibilValidator,
        IValidator<SubmitRecommendationDto> recommendationValidator)
    {
        _loanOfficerService = loanOfficerService;
        _statusValidator = statusValidator;
        _assignValidator = assignValidator;
        _reviewValidator = reviewValidator;
        _kycValidator = kycValidator;
        _cibilValidator = cibilValidator;
        _recommendationValidator = recommendationValidator;
    }

    // GET: api/loanofficer
    [HttpGet]
    public async Task<IActionResult> GetAllOfficers()
    {
        var officers = await _loanOfficerService.GetAllOfficersAsync();
        return Ok(officers);
    }

    // GET: api/loanofficer/{id}
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetOfficerById(int id)
    {
        if (id <= 0)
        {
            return BadRequest(new { message = "Officer ID must be greater than zero." });
        }

        var officer = await _loanOfficerService.GetOfficerByIdAsync(id);
        if (officer is null)
        {
            return NotFound(new { message = $"Loan officer with ID {id} was not found." });
        }

        return Ok(officer);
    }

    // GET: api/loanofficer/{id}/applications
    [HttpGet("{id:int}/applications")]
    public async Task<IActionResult> GetAssignedApplications(int id)
    {
        if (id <= 0)
        {
            return BadRequest(new { message = "Officer ID must be greater than zero." });
        }

        if (User.IsInRole("LoanOfficer") &&
            User.FindFirstValue("employeeId") != id.ToString())
        {
            return Forbid();
        }

        try
        {
            var applications = await _loanOfficerService.GetAssignedApplicationsAsync(id);
            return Ok(applications);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    // GET: api/loanofficer/{id}/dashboard
    [Authorize(Roles = "LoanOfficer")]
    [HttpGet("{id:int}/dashboard")]
    public async Task<IActionResult> GetOfficerDashboard(int id)
    {
        if (id <= 0)
        {
            return BadRequest(new { message = "Officer ID must be greater than zero." });
        }

        if (User.FindFirstValue("employeeId") != id.ToString())
        {
            return Forbid();
        }

        try
        {
            var dashboard = await _loanOfficerService.GetOfficerDashboardAsync(id);
            return Ok(dashboard);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    // PATCH: api/loanofficer/{id}/status
    [Authorize(Roles = "Admin")]
    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> UpdateOfficerStatus(
        int id,
        [FromBody] UpdateOfficerStatusDto request)
    {
        if (id <= 0)
        {
            return BadRequest(new { message = "Officer ID must be greater than zero." });
        }

        var validationResult = await _statusValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            return ValidationErrorResponse(validationResult);
        }

        var updated = await _loanOfficerService.UpdateOfficerStatusAsync(id, request);
        if (updated is null)
        {
            return NotFound(new { message = $"Loan officer with ID {id} was not found." });
        }

        return Ok(updated);
    }

    // GET: api/loanofficer/applications/pending
    [HttpGet("applications/pending")]
    public async Task<IActionResult> GetPendingApplications()
    {
        var applications = await _loanOfficerService.GetPendingApplicationsAsync();

        if (User.IsInRole("LoanOfficer"))
        {
            var officerId = User.GetEmployeeId();
            if (!officerId.HasValue)
            {
                return Forbid();
            }

            applications = applications
                .Where(a => !a.AssignedOfficerId.HasValue || a.AssignedOfficerId.Value == officerId.Value)
                .ToList();
        }

        return Ok(applications);
    }

    // GET: api/loanofficer/applications/{id}
    [HttpGet("applications/{id:int}")]
    public async Task<IActionResult> GetApplicationDetail(int id)
    {
        if (id <= 0)
        {
            return BadRequest(new { message = "Application ID must be greater than zero." });
        }

        var detail = await _loanOfficerService.GetApplicationDetailAsync(id);
        if (detail is null)
        {
            return NotFound(new { message = $"Loan application with ID {id} was not found." });
        }

        if (User.IsInRole("LoanOfficer") &&
            (!detail.AssignedOfficerId.HasValue || User.IsOfficerMismatch(detail.AssignedOfficerId.Value)))
        {
            return Forbid();
        }

        return Ok(detail);
    }

    // PATCH: api/loanofficer/applications/{id}/assign
    [HttpPatch("applications/{id:int}/assign")]
    public async Task<IActionResult> AssignApplication(
        int id,
        [FromBody] AssignOfficerDto request)
    {
        if (id <= 0)
        {
            return BadRequest(new { message = "Application ID must be greater than zero." });
        }

        var validationResult = await _assignValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            return ValidationErrorResponse(validationResult);
        }

        if (User.IsOfficerMismatch(request.OfficerId))
        {
            return Forbid();
        }

        try
        {
            var result = await _loanOfficerService.AssignApplicationAsync(
                id,
                request,
                allowReassign: User.IsInRole("Admin"));
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    // POST: api/loanofficer/applications/{id}/review
    [Authorize(Roles = "LoanOfficer")]
    [HttpPost("applications/{id:int}/review")]
    public async Task<IActionResult> SubmitReview(
        int id,
        [FromBody] SubmitReviewDto request)
    {
        if (id <= 0)
        {
            return BadRequest(new { message = "Application ID must be greater than zero." });
        }

        var validationResult = await _reviewValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            return ValidationErrorResponse(validationResult);
        }

        if (User.IsOfficerMismatch(request.OfficerId))
        {
            return Forbid();
        }

        try
        {
            var result = await _loanOfficerService.SubmitReviewAsync(id, request);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    // POST: api/loanofficer/applications/{id}/verify-kyc
    [Authorize(Roles = "LoanOfficer")]
    [HttpPost("applications/{id:int}/verify-kyc")]
    public async Task<IActionResult> VerifyKyc(
        int id,
        [FromBody] VerifyKycDto request)
    {
        if (id <= 0)
        {
            return BadRequest(new { message = "Application ID must be greater than zero." });
        }

        var validationResult = await _kycValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            return ValidationErrorResponse(validationResult);
        }

        if (User.IsOfficerMismatch(request.OfficerId))
        {
            return Forbid();
        }

        try
        {
            var result = await _loanOfficerService.VerifyKycAsync(id, request);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    // POST: api/loanofficer/applications/{id}/check-cibil
    [Authorize(Roles = "LoanOfficer")]
    [HttpPost("applications/{id:int}/check-cibil")]
    public async Task<IActionResult> CheckCibil(
        int id,
        [FromBody] CheckCibilDto request)
    {
        if (id <= 0)
        {
            return BadRequest(new { message = "Application ID must be greater than zero." });
        }

        var validationResult = await _cibilValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            return ValidationErrorResponse(validationResult);
        }

        if (User.IsOfficerMismatch(request.OfficerId))
        {
            return Forbid();
        }

        try
        {
            var result = await _loanOfficerService.CheckCibilAsync(id, request);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    // POST: api/loanofficer/applications/{id}/recommendation
    [Authorize(Roles = "LoanOfficer")]
    [HttpPost("applications/{id:int}/recommendation")]
    public async Task<IActionResult> SubmitRecommendation(
        int id,
        [FromBody] SubmitRecommendationDto request)
    {
        if (id <= 0)
        {
            return BadRequest(new { message = "Application ID must be greater than zero." });
        }

        var validationResult = await _recommendationValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            return ValidationErrorResponse(validationResult);
        }

        if (User.IsOfficerMismatch(request.OfficerId))
        {
            return Forbid();
        }

        try
        {
            var result = await _loanOfficerService.SubmitRecommendationAsync(id, request);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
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
