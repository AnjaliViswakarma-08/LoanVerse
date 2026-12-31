using FluentValidation;
using LoanVerse.DTOs.Disbursement;
using LoanVerse.Helpers;
using LoanVerse.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoanVerse.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DisbursementController : ControllerBase
{
    private readonly IDisbursementService _disbursementService;
    private readonly IValidator<InitiateDisbursementDto> _validator;

    public DisbursementController(
        IDisbursementService disbursementService,
        IValidator<InitiateDisbursementDto> validator)
    {
        _disbursementService = disbursementService;
        _validator = validator;
    }

    // POST: api/disbursement/{applicationId}
    [Authorize(Roles = "Admin")]
    [HttpPost("{applicationId:int}")]
    public async Task<IActionResult> InitiateDisbursement(
        int applicationId,
        [FromBody] InitiateDisbursementDto request)
    {
        if (applicationId <= 0)
        {
            return BadRequest(new { message = "Application ID must be greater than zero." });
        }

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

        try
        {
            var result = await _disbursementService.InitiateDisbursementAsync(applicationId, request);

            return CreatedAtAction(
                nameof(GetDisbursementStatus),
                new { applicationId },
                result);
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

    // GET: api/disbursement/{applicationId}/status
    [Authorize]
    [HttpGet("{applicationId:int}/status")]
    public async Task<IActionResult> GetDisbursementStatus(int applicationId)
    {
        if (applicationId <= 0)
        {
            return BadRequest(new { message = "Application ID must be greater than zero." });
        }

        var result = await _disbursementService.GetDisbursementStatusAsync(applicationId);
        if (result is null)
        {
            return NotFound(new
            {
                message = $"Disbursement record for application ID {applicationId} was not found."
            });
        }

        if (User.IsCustomerMismatch(result.CustomerId))
        {
            return Forbid();
        }

        return Ok(result);
    }
}
