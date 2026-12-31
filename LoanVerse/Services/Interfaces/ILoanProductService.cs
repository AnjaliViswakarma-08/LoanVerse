using LoanVerse.DTOs.LoanProduct;

namespace LoanVerse.Services.Interfaces;

public interface ILoanProductService
{
    Task<List<LoanProductResponseDto>> GetAllProductsAsync();

    Task<List<LoanProductResponseDto>> GetAvailableProductsAsync();

    Task<LoanProductResponseDto?> GetProductByIdAsync(int productId);

    Task<LoanProductResponseDto> CreateProductAsync(CreateLoanProductDto request);

    Task<LoanProductResponseDto?> UpdateProductAsync(
        int productId,
        UpdateLoanProductDto request);

    Task<LoanProductResponseDto?> UpdateProductStatusAsync(
        int productId,
        UpdateLoanProductStatusDto request);
}
