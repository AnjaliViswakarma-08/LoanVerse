using AutoMapper;
using LoanVerse.DTOs.LoanProduct;
using LoanVerse.Models;
using LoanVerse.Repositories.Interfaces;
using LoanVerse.Services.Interfaces;

namespace LoanVerse.Services;

public class LoanProductService : ILoanProductService
{
    private readonly ILoanProductRepository _loanProductRepository;
    private readonly IMapper _mapper;

    public LoanProductService(
        ILoanProductRepository loanProductRepository,
        IMapper mapper)
    {
        _loanProductRepository = loanProductRepository;
        _mapper = mapper;
    }

    public async Task<List<LoanProductResponseDto>> GetAllProductsAsync()
    {
        var products = await _loanProductRepository.GetAllAsync();
        return _mapper.Map<List<LoanProductResponseDto>>(products);
    }

    public async Task<List<LoanProductResponseDto>> GetAvailableProductsAsync()
    {
        var products = await _loanProductRepository.GetAvailableAsync();
        return _mapper.Map<List<LoanProductResponseDto>>(products);
    }

    public async Task<LoanProductResponseDto?> GetProductByIdAsync(int productId)
    {
        var product = await _loanProductRepository.GetByIdAsync(productId);

        if (product is null)
        {
            return null;
        }

        return _mapper.Map<LoanProductResponseDto>(product);
    }

    public async Task<LoanProductResponseDto> CreateProductAsync(
        CreateLoanProductDto request)
    {
        var normalizedName = request.ProductName.Trim();

        if (await _loanProductRepository.ProductNameExistsAsync(normalizedName))
        {
            throw new InvalidOperationException(
                $"A loan product named '{normalizedName}' already exists.");
        }

        var product = _mapper.Map<LoanProduct>(request);
        product.ProductName = normalizedName;

        await _loanProductRepository.AddAsync(product);
        await _loanProductRepository.SaveChangesAsync();

        return _mapper.Map<LoanProductResponseDto>(product);
    }

    public async Task<LoanProductResponseDto?> UpdateProductAsync(
        int productId,
        UpdateLoanProductDto request)
    {
        var product = await _loanProductRepository.GetByIdForUpdateAsync(productId);

        if (product is null)
        {
            return null;
        }

        var normalizedName = request.ProductName.Trim();

        if (await _loanProductRepository.ProductNameExistsAsync(
                normalizedName,
                excludeProductId: productId))
        {
            throw new InvalidOperationException(
                $"A loan product named '{normalizedName}' already exists.");
        }

        _mapper.Map(request, product);
        product.ProductName = normalizedName;

        await _loanProductRepository.SaveChangesAsync();

        return _mapper.Map<LoanProductResponseDto>(product);
    }

    public async Task<LoanProductResponseDto?> UpdateProductStatusAsync(
        int productId,
        UpdateLoanProductStatusDto request)
    {
        var product = await _loanProductRepository.GetByIdForUpdateAsync(productId);

        if (product is null)
        {
            return null;
        }

        product.IsActive = request.IsActive;
        await _loanProductRepository.SaveChangesAsync();

        return _mapper.Map<LoanProductResponseDto>(product);
    }
}
