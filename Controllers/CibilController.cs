using FluentValidation;
using LoanVerse.DTOs.CibilKyc;
using LoanVerse.Helpers;
using LoanVerse.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoanVerse.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CibilController : ControllerBase
{
    private readonly ICibilKycService _cibilKycService;
    private readonly IValidator<CibilCheckRequestDto> _validator;

    public CibilController(
        ICibilKycService cibilKycService,
        IValidator<CibilCheckRequestDto> validator)
    {
        _cibilKycService = cibilKycService;
        _validator = validator;
    }

    // POST: api/cibil/check
    [Authorize(Roles = "LoanOfficer,Admin")]
    [HttpPost("check")]
    public async Task<IActionResult> CheckCibil([FromBody] CibilCheckRequestDto request)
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

        try
        {
            var result = await _cibilKycService.CheckCibilAsync(request);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    // GET: api/cibil/customer/{customerId}
    [Authorize]
    [HttpGet("customer/{customerId:int}")]
    public async Task<IActionResult> GetCustomerCibilHistory(int customerId)
    {
        if (customerId <= 0)
        {
            return BadRequest(new { message = "Customer ID must be greater than zero." });
        }

        if (User.IsCustomerMismatch(customerId))
        {
            return Forbid();
        }

        try
        {
            var history = await _cibilKycService.GetCustomerCibilHistoryAsync(customerId);
            return Ok(history);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    // GET: api/cibil/application/{applicationId}
    [Authorize]
    [HttpGet("application/{applicationId:int}")]
    public async Task<IActionResult> GetApplicationCibil(int applicationId)
    {
        if (applicationId <= 0)
        {
            return BadRequest(new { message = "Application ID must be greater than zero." });
        }

        var record = await _cibilKycService.GetApplicationCibilAsync(applicationId);
        if (record is null)
        {
            return NotFound(new
            {
                message = $"CIBIL details for application ID {applicationId} were not found."
            });
        }

        if (User.IsCustomerMismatch(record.CustomerId))
        {
            return Forbid();
        }

        return Ok(record);
    }
}
