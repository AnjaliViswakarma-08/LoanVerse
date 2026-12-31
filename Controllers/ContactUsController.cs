using FluentValidation;
using LoanVerse.DTOs.ContactUs;
using LoanVerse.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoanVerse.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ContactUsController : ControllerBase
{
    private readonly IContactUsService _contactUsService;
    private readonly IValidator<CreateContactUsDto> _createValidator;
    private readonly IValidator<UpdateContactUsStatusDto> _statusValidator;

    public ContactUsController(
        IContactUsService contactUsService,
        IValidator<CreateContactUsDto> createValidator,
        IValidator<UpdateContactUsStatusDto> statusValidator)
    {
        _contactUsService = contactUsService;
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
        return item is null
            ? NotFound(new { message = $"Support request with ID {id} was not found." })
            : Ok(item);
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
