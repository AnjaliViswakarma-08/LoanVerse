using FluentValidation;
using LoanVerse.DTOs.LoanProduct;
using LoanVerse.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoanVerse.Controllers;

[ApiController]
[Route("api/[controller]")]
public class LoanProductController : ControllerBase
{
    private readonly ILoanProductService _loanProductService;
    private readonly IValidator<CreateLoanProductDto> _createValidator;
    private readonly IValidator<UpdateLoanProductDto> _updateValidator;

    public LoanProductController(
        ILoanProductService loanProductService,
        IValidator<CreateLoanProductDto> createValidator,
        IValidator<UpdateLoanProductDto> updateValidator)
    {
        _loanProductService = loanProductService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    // GET: api/loanproduct
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GetAllProducts()
    {
        var products = await _loanProductService.GetAllProductsAsync();
        return Ok(products);
    }

    // GET: api/loanproduct/available
    [AllowAnonymous]
    [HttpGet("available")]
    public async Task<IActionResult> GetAvailableProducts()
    {
        var products = await _loanProductService.GetAvailableProductsAsync();
        return Ok(products);
    }

    // GET: api/loanproduct/{id}
    [AllowAnonymous]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetProductById(int id)
    {
        if (id <= 0)
        {
            return BadRequest(new
            {
                message = "Product ID must be greater than zero."
            });
        }

        var product = await _loanProductService.GetProductByIdAsync(id);

        if (product is null)
        {
            return NotFound(new
            {
                message = $"Loan product with ID {id} was not found."
            });
        }

        return Ok(product);
    }

    // POST: api/loanproduct
    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<IActionResult> CreateProduct(
        [FromBody] CreateLoanProductDto request)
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
            var created = await _loanProductService.CreateProductAsync(request);

            return CreatedAtAction(
                nameof(GetProductById),
                new { id = created.ProductId },
                created);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    // PUT: api/loanproduct/{id}
    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateProduct(
        int id,
        [FromBody] UpdateLoanProductDto request)
    {
        if (id <= 0)
        {
            return BadRequest(new
            {
                message = "Product ID must be greater than zero."
            });
        }

        var validationResult = await _updateValidator.ValidateAsync(request);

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
            var updated = await _loanProductService.UpdateProductAsync(id, request);

            if (updated is null)
            {
                return NotFound(new
                {
                    message = $"Loan product with ID {id} was not found."
                });
            }

            return Ok(updated);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    // PATCH: api/loanproduct/{id}/status
    [Authorize(Roles = "Admin")]
    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> UpdateProductStatus(
        int id,
        [FromBody] UpdateLoanProductStatusDto request)
    {
        if (id <= 0)
        {
            return BadRequest(new
            {
                message = "Product ID must be greater than zero."
            });
        }

        var updated = await _loanProductService.UpdateProductStatusAsync(id, request);

        if (updated is null)
        {
            return NotFound(new
            {
                message = $"Loan product with ID {id} was not found."
            });
        }

        return Ok(updated);
    }
}
