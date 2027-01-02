using System.Security.Claims;
using FluentValidation;
using LoanVerse.Constants;
using LoanVerse.DTOs.Customer;
using LoanVerse.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LoanVerse.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CustomerController : ControllerBase
{
    private readonly ICustomerService _customerService;
    private readonly IValidator<CustomerRegistrationDto> _validator;
    private readonly IValidator<UpdateCustomerDto> _updateValidator;

    public CustomerController(
        ICustomerService customerService,
        IValidator<CustomerRegistrationDto> validator,
        IValidator<UpdateCustomerDto> updateValidator)
    {
        _customerService = customerService;
        _validator = validator;
        _updateValidator = updateValidator;
    }

    // POST: api/customer/register
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.CustomerRegister)]
    [HttpPost("register")]
    public async Task<IActionResult> RegisterCustomer(
        [FromBody] CustomerRegistrationDto request)
    {
        var validationResult = await _validator.ValidateAsync(request);

        if (!validationResult.IsValid)
        {
            return BadRequest(new
            {
                errors = validationResult.Errors.Select(
                    e => new
                    {
                        field = e.PropertyName,
                        message = e.ErrorMessage
                    })
            });
        }

        try
        {
            var result = await _customerService.RegisterCustomerAsync(request);

            return CreatedAtAction(
                nameof(GetCustomerById),
                new { id = result.CustomerId },
                result
            );
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    // GET: api/customer/{id}
    [Authorize(Roles = "Customer,Admin,LoanOfficer")]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetCustomerById(int id)
    {
        if (id <= 0)
        {
            return BadRequest(new
            {
                message = "Customer ID must be greater than zero."
            });
        }

        if (User.IsInRole("Customer") &&
            User.FindFirstValue("customerId") != id.ToString())
        {
            return Forbid();
        }

        var customer = await _customerService.GetCustomerByIdAsync(id);

        if (customer is null)
        {
            return NotFound(new
            {
                message = $"Customer with ID {id} was not found."
            });
        }

        return Ok(customer);
    }

    // GET: api/customer/{id}/profile
    [Authorize(Roles = "Customer,Admin,LoanOfficer")]
    [HttpGet("{id:int}/profile")]
    public async Task<IActionResult> GetCustomerProfile(int id)
    {
        if (id <= 0)
        {
            return BadRequest(new
            {
                message = "Customer ID must be greater than zero."
            });
        }

        if (User.IsInRole("Customer") &&
            User.FindFirstValue("customerId") != id.ToString())
        {
            return Forbid();
        }

        var profile = await _customerService.GetCustomerProfileAsync(id);

        if (profile is null)
        {
            return NotFound(new
            {
                message = $"Customer with ID {id} was not found."
            });
        }

        return Ok(profile);
    }

    // PUT: api/customer/{id}
    [Authorize(Roles = "Customer,Admin")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateCustomer(
        int id,
        [FromBody] UpdateCustomerDto request)
    {
        if (id <= 0)
        {
            return BadRequest(new
            {
                message = "Customer ID must be greater than zero."
            });
        }

        if (User.IsInRole("Customer") &&
            User.FindFirstValue("customerId") != id.ToString())
        {
            return Forbid();
        }

        var validationResult = await _updateValidator.ValidateAsync(request);

        if (!validationResult.IsValid)
        {
            return BadRequest(new
            {
                errors = validationResult.Errors.Select(
                    e => new
                    {
                        field = e.PropertyName,
                        message = e.ErrorMessage
                    })
            });
        }

        var updatedCustomer = await _customerService.UpdateCustomerAsync(id, request);

        if (updatedCustomer is null)
        {
            return NotFound(new
            {
                message = $"Customer with ID {id} was not found."
            });
        }

        return Ok(updatedCustomer);
    }

    // GET: api/customer/check-email?email=...
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.CheckEmail)]
    [HttpGet("check-email")]
    public async Task<IActionResult> CheckEmail([FromQuery] string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return BadRequest(new
            {
                message = "Email query parameter is required."
            });
        }

        var normalizedEmail = email.Trim().ToLowerInvariant();
        var exists = await _customerService.EmailExistsAsync(normalizedEmail);

        return Ok(new
        {
            email = normalizedEmail,
            exists
        });
    }

    // GET: api/customer/check-pan?panNumber=...
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.CheckPan)]
    [HttpGet("check-pan")]
    public async Task<IActionResult> CheckPan([FromQuery] string? panNumber)
    {
        if (string.IsNullOrWhiteSpace(panNumber))
        {
            return BadRequest(new
            {
                message = "PAN number query parameter is required."
            });
        }

        var normalizedPan = panNumber.Trim().ToUpperInvariant();
        var exists = await _customerService.PanNumberExistsAsync(normalizedPan);

        return Ok(new
        {
            panNumber = normalizedPan,
            exists
        });
    }
}
