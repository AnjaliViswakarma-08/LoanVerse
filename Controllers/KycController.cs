using FluentValidation;
using LoanVerse.DTOs.CibilKyc;
using LoanVerse.Helpers;
using LoanVerse.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoanVerse.Controllers;

[ApiController]
[Route("api/[controller]")]
public class KycController : ControllerBase
{
    private readonly ICibilKycService _cibilKycService;
    private readonly IValidator<KycVerifyRequestDto> _validator;

    public KycController(
        ICibilKycService cibilKycService,
        IValidator<KycVerifyRequestDto> validator)
    {
        _cibilKycService = cibilKycService;
        _validator = validator;
    }

    // POST: api/kyc/verify
    [Authorize(Roles = "LoanOfficer,Admin")]
    [HttpPost("verify")]
    public async Task<IActionResult> VerifyKyc([FromBody] KycVerifyRequestDto request)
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
            var result = await _cibilKycService.VerifyKycAsync(request);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    // GET: api/kyc/application/{applicationId}/status
    [Authorize]
    [HttpGet("application/{applicationId:int}/status")]
    public async Task<IActionResult> GetKycStatus(int applicationId)
    {
        if (applicationId <= 0)
        {
            return BadRequest(new { message = "Application ID must be greater than zero." });
        }

        try
        {
            var result = await _cibilKycService.GetKycStatusAsync(applicationId);
            if (User.IsCustomerMismatch(result.CustomerId))
            {
                return Forbid();
            }

            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }
}
