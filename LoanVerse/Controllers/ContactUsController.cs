using FluentValidation;
using LoanVerse.DTOs.ContactUs;
using LoanVerse.Helpers;
using LoanVerse.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoanVerse.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ContactUsController : ControllerBase
{
    private readonly IContactUsService _contactUsService;
    private readonly ILoanApplicationService _loanApplicationService;
    private readonly IValidator<CreateContactUsDto> _createValidator;
    private readonly IValidator<UpdateContactUsStatusDto> _statusValidator;

    public ContactUsController(
        IContactUsService contactUsService,
        ILoanApplicationService loanApplicationService,
        IValidator<CreateContactUsDto> createValidator,
        IValidator<UpdateContactUsStatusDto> statusValidator)
    {
        _contactUsService = contactUsService;
        _loanApplicationService = loanApplicationService;
        _createValidator = createValidator;
        _statusValidator = statusValidator;
    }

    // POST: api/contactus
    [Authorize(Roles = "Customer")]
    [HttpPost]
    public async Task<IActionResult> SubmitSupportRequest(
        [FromBody] CreateContactUsDto request)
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

        var app = await _loanApplicationService.GetApplicationByIdAsync(request.ApplicationId);
        if (app is null)
        {
            return NotFound(new { message = $"Loan application with ID {request.ApplicationId} was not found." });
        }

        if (User.IsCustomerMismatch(app.CustomerId))
        {
            return Forbid();
        }

        try
        {
            var created = await _contactUsService.SubmitRequestAsync(request);
            return CreatedAtAction(
                nameof(GetSupportRequestById),
                new { id = created.ContactId },
                created);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    // GET: api/contactus?status=Open
    [Authorize(Roles = "Admin,LoanOfficer")]
    [HttpGet]
    public async Task<IActionResult> GetAllSupportRequests([FromQuery] string? status)
    {
        var list = await _contactUsService.GetAllRequestsAsync(status);
        return Ok(list);
    }

    // GET: api/contactus/{id}
    [Authorize]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetSupportRequestById(int id)
    {
        if (id <= 0)
        {
            return BadRequest(new { message = "Contact request ID must be greater than zero." });
        }

        var item = await _contactUsService.GetByIdAsync(id);
        if (item is null)
        {
            return NotFound(new { message = $"Support request with ID {id} was not found." });
        }

        if (User.IsCustomerMismatch(item.CustomerId))
        {
            return Forbid();
        }

        return Ok(item);
    }

    // GET: api/contactus/customer/{customerId}
    [Authorize(Roles = "Customer,Admin,LoanOfficer")]
    [HttpGet("customer/{customerId:int}")]
    public async Task<IActionResult> GetCustomerSupportRequests(int customerId)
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
            var list = await _contactUsService.GetByCustomerIdAsync(customerId);
            return Ok(list);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    // PATCH: api/contactus/{id}/status
    [Authorize(Roles = "Admin,LoanOfficer")]
    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> UpdateStatus(
        int id,
        [FromBody] UpdateContactUsStatusDto request)
    {
        if (id <= 0)
        {
            return BadRequest(new { message = "Contact request ID must be greater than zero." });
        }

        var validationResult = await _statusValidator.ValidateAsync(request);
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

        var updated = await _contactUsService.UpdateStatusAsync(id, request);
        return updated is null
            ? NotFound(new { message = $"Support request with ID {id} was not found." })
            : Ok(updated);
    }
}
