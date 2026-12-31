using FluentValidation;
using LoanVerse.DTOs.Feedback;
using LoanVerse.Helpers;
using LoanVerse.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoanVerse.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FeedbackController : ControllerBase
{
    private readonly IFeedbackService _feedbackService;
    private readonly IValidator<CreateFeedbackDto> _validator;

    public FeedbackController(
        IFeedbackService feedbackService,
        IValidator<CreateFeedbackDto> validator)
    {
        _feedbackService = feedbackService;
        _validator = validator;
    }

    // POST: api/feedback
    [Authorize(Roles = "Customer")]
    [HttpPost]
    public async Task<IActionResult> SubmitFeedback([FromBody] CreateFeedbackDto request)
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

        if (User.IsCustomerMismatch(request.CustomerId))
        {
            return Forbid();
        }

        try
        {
            var created = await _feedbackService.SubmitFeedbackAsync(request);
            return CreatedAtAction(
                nameof(GetFeedbackById),
                new { id = created.FeedbackId },
                created);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    // GET: api/feedback
    [Authorize(Roles = "Admin,LoanOfficer")]
    [HttpGet]
    public async Task<IActionResult> GetAllFeedback()
    {
        var list = await _feedbackService.GetAllFeedbackAsync();
        return Ok(list);
    }

    // GET: api/feedback/{id}
    [Authorize]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetFeedbackById(int id)
    {
        if (id <= 0)
        {
            return BadRequest(new { message = "Feedback ID must be greater than zero." });
        }

        var item = await _feedbackService.GetFeedbackByIdAsync(id);
        if (item is null)
        {
            return NotFound(new { message = $"Feedback with ID {id} was not found." });
        }

        if (User.IsCustomerMismatch(item.CustomerId))
        {
            return Forbid();
        }

        return Ok(item);
    }

    // GET: api/feedback/customer/{customerId}
    [Authorize]
    [HttpGet("customer/{customerId:int}")]
    public async Task<IActionResult> GetFeedbackByCustomer(int customerId)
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
            var list = await _feedbackService.GetFeedbackByCustomerIdAsync(customerId);
            return Ok(list);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    // DELETE: api/feedback/{id}
    [Authorize(Roles = "Admin,Customer")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteFeedback(int id)
    {
        if (id <= 0)
        {
            return BadRequest(new { message = "Feedback ID must be greater than zero." });
        }

        var existing = await _feedbackService.GetFeedbackByIdAsync(id);
        if (existing is null)
        {
            return NotFound(new { message = $"Feedback with ID {id} was not found." });
        }

        if (User.IsCustomerMismatch(existing.CustomerId))
        {
            return Forbid();
        }

        var deleted = await _feedbackService.DeleteFeedbackAsync(id);
        return deleted
            ? NoContent()
            : NotFound(new { message = $"Feedback with ID {id} was not found." });
    }
}
