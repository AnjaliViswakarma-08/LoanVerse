using FluentValidation;
using LoanVerse.DTOs.Notification;
using LoanVerse.Helpers;
using LoanVerse.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoanVerse.Controllers;

[ApiController]
[Route("api/[controller]")]
public class NotificationController : ControllerBase
{
    private readonly INotificationService _notificationService;
    private readonly IValidator<CreateNotificationDto> _validator;

    public NotificationController(
        INotificationService notificationService,
        IValidator<CreateNotificationDto> validator)
    {
        _notificationService = notificationService;
        _validator = validator;
    }

    // POST: api/notification (helper endpoint to create/simulate notifications)
    [Authorize(Roles = "Admin,LoanOfficer")]
    [HttpPost]
    public async Task<IActionResult> CreateNotification(
        [FromBody] CreateNotificationDto request)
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
            var created = await _notificationService.CreateNotificationAsync(request);
            return CreatedAtAction(
                nameof(GetNotificationById),
                new { id = created.NotificationId },
                created);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    // GET: api/notification/customer/{customerId}
    [Authorize(Roles = "Customer")]
    [HttpGet("customer/{customerId:int}")]
    public async Task<IActionResult> GetCustomerNotifications(int customerId)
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
            var list = await _notificationService.GetByCustomerIdAsync(customerId);
            return Ok(list);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    // GET: api/notification/{id}
    [Authorize]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetNotificationById(int id)
    {
        if (id <= 0)
        {
            return BadRequest(new { message = "Notification ID must be greater than zero." });
        }

        var item = await _notificationService.GetByIdAsync(id);
        if (item is null)
        {
            return NotFound(new { message = $"Notification with ID {id} was not found." });
        }

        if (User.IsCustomerMismatch(item.CustomerId))
        {
            return Forbid();
        }

        return Ok(item);
    }

    // PATCH: api/notification/{id}/read
    [Authorize(Roles = "Customer")]
    [HttpPatch("{id:int}/read")]
    public async Task<IActionResult> MarkAsRead(int id)
    {
        if (id <= 0)
        {
            return BadRequest(new { message = "Notification ID must be greater than zero." });
        }

        var existing = await _notificationService.GetByIdAsync(id);
        if (existing is null)
        {
            return NotFound(new { message = $"Notification with ID {id} was not found." });
        }

        if (User.IsCustomerMismatch(existing.CustomerId))
        {
            return Forbid();
        }

        var updated = await _notificationService.MarkAsReadAsync(id);
        return updated is null
            ? NotFound(new { message = $"Notification with ID {id} was not found." })
            : Ok(updated);
    }

    // PATCH: api/notification/customer/{customerId}/read-all
    [Authorize(Roles = "Customer")]
    [HttpPatch("customer/{customerId:int}/read-all")]
    public async Task<IActionResult> MarkAllAsRead(int customerId)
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
            var count = await _notificationService.MarkAllAsReadAsync(customerId);
            return Ok(new { customerId, markedReadCount = count });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }
}
