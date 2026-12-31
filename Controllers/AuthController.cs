using System.Security.Claims;
using FluentValidation;
using LoanVerse.DTOs.Auth;
using LoanVerse.DTOs.Customer;
using LoanVerse.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoanVerse.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ICustomerService _customerService;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IWebHostEnvironment _environment;
    private readonly IValidator<CustomerRegistrationDto> _registerValidator;
    private readonly IValidator<LoginRequestDto> _loginValidator;
    private readonly IValidator<RefreshTokenRequestDto> _refreshValidator;
    private readonly IValidator<ForgotPasswordDto> _forgotValidator;
    private readonly IValidator<VerifyOtpDto> _verifyOtpValidator;
    private readonly IValidator<ResetPasswordDto> _resetValidator;

    public AuthController(
        IAuthService authService,
        ICustomerService customerService,
        IJwtTokenService jwtTokenService,
        IWebHostEnvironment environment,
        IValidator<CustomerRegistrationDto> registerValidator,
        IValidator<LoginRequestDto> loginValidator,
        IValidator<RefreshTokenRequestDto> refreshValidator,
        IValidator<ForgotPasswordDto> forgotValidator,
        IValidator<VerifyOtpDto> verifyOtpValidator,
        IValidator<ResetPasswordDto> resetValidator)
    {
        _authService = authService;
        _customerService = customerService;
        _jwtTokenService = jwtTokenService;
        _environment = environment;
        _registerValidator = registerValidator;
        _loginValidator = loginValidator;
        _refreshValidator = refreshValidator;
        _forgotValidator = forgotValidator;
        _verifyOtpValidator = verifyOtpValidator;
        _resetValidator = resetValidator;
    }

    // POST: api/auth/customer/register
    [AllowAnonymous]
    [HttpPost("customer/register")]
    public async Task<IActionResult> RegisterCustomer(
        [FromBody] CustomerRegistrationDto request)
    {
        var validationResult = await _registerValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            return ValidationErrorResponse(validationResult);
        }

        try
        {
            var created = await _customerService.RegisterCustomerAsync(request);
            return CreatedAtAction(
                nameof(CustomerController.GetCustomerById),
                "Customer",
                new { id = created.CustomerId },
                created);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    // POST: api/auth/customer/login
    [AllowAnonymous]
    [HttpPost("customer/login")]
    public async Task<IActionResult> CustomerLogin([FromBody] LoginRequestDto request)
    {
        var validationResult = await _loginValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            return ValidationErrorResponse(validationResult);
        }

        try
        {
            var response = await _authService.CustomerLoginAsync(request);
            return Ok(response);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
    }

    // POST: api/auth/employee/login
    [AllowAnonymous]
    [HttpPost("employee/login")]
    public async Task<IActionResult> EmployeeLogin([FromBody] LoginRequestDto request)
    {
        var validationResult = await _loginValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            return ValidationErrorResponse(validationResult);
        }

        try
        {
            var response = await _authService.EmployeeLoginAsync(request);
            return Ok(response);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
    }

    // GET: api/auth/me (helps frontend verify active session & RBAC redirect on reload)
    [Authorize]
    [HttpGet("me")]
    public IActionResult GetCurrentUser()
    {
        var role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;

        return Ok(new
        {
            fullName = User.FindFirstValue(ClaimTypes.Name),
            email = User.FindFirstValue(ClaimTypes.Email),
            role,
            customerId = User.FindFirstValue("customerId"),
            employeeId = User.FindFirstValue("employeeId"),
            redirectUrl = _jwtTokenService.GetDashboardRedirectUrl(role)
        });
    }

    // POST: api/auth/refresh-token
    [AllowAnonymous]
    [HttpPost("refresh-token")]
    public async Task<IActionResult> RefreshToken(
        [FromBody] RefreshTokenRequestDto request)
    {
        var validationResult = await _refreshValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            return ValidationErrorResponse(validationResult);
        }

        try
        {
            var response = _authService.RefreshToken(request);
            return Ok(response);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
    }

    // POST: api/auth/logout
    [AllowAnonymous]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromBody] RefreshTokenRequestDto request)
    {
        var validationResult = await _refreshValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            return ValidationErrorResponse(validationResult);
        }

        _authService.Logout(request);
        return Ok(new { message = "Logged out successfully." });
    }

    // POST: api/auth/forgot-password
    [AllowAnonymous]
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDto request)
    {
        var validationResult = await _forgotValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            return ValidationErrorResponse(validationResult);
        }

        var otp = await _authService.ForgotPasswordAsync(request);

        if (_environment.IsDevelopment() && otp is not null)
        {
            return Ok(new
            {
                message = "If the email is registered, an OTP has been generated.",
                devOtp = otp
            });
        }

        return Ok(new
        {
            message = "If the email is registered, an OTP has been generated."
        });
    }

    // POST: api/auth/verify-otp
    [AllowAnonymous]
    [HttpPost("verify-otp")]
    public async Task<IActionResult> VerifyOtp([FromBody] VerifyOtpDto request)
    {
        var validationResult = await _verifyOtpValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            return ValidationErrorResponse(validationResult);
        }

        try
        {
            var isValid = await _authService.VerifyOtpAsync(request);
            if (!isValid)
            {
                return BadRequest(new { message = "Invalid OTP code." });
            }

            return Ok(new { message = "OTP verified successfully.", isValid = true });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    // POST: api/auth/reset-password
    [AllowAnonymous]
    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto request)
    {
        var validationResult = await _resetValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            return ValidationErrorResponse(validationResult);
        }

        try
        {
            await _authService.ResetPasswordAsync(request);
            return Ok(new { message = "Password reset successfully." });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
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
