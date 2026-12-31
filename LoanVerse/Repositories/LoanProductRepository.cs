using LoanVerse.Data;
using LoanVerse.Models;
using LoanVerse.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LoanVerse.Repositories;

public class LoanProductRepository : ILoanProductRepository
{
    private readonly AppDbContext _context;

    public LoanProductRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<LoanProduct>> GetAllAsync()
    {
        return await _context.LoanProducts
            .AsNoTracking()
            .OrderBy(p => p.ProductId)
            .ToListAsync();
    }

    public async Task<List<LoanProduct>> GetAvailableAsync()
    {
        return await _context.LoanProducts
            .AsNoTracking()
            .Where(p => p.IsActive)
            .OrderBy(p => p.ProductId)
            .ToListAsync();
    }

    public async Task<LoanProduct?> GetByIdAsync(int productId)
    {
        return await _context.LoanProducts
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.ProductId == productId);
    }

    public async Task<LoanProduct?> GetByIdForUpdateAsync(int productId)
    {
        return await _context.LoanProducts
            .FirstOrDefaultAsync(p => p.ProductId == productId);
    }

    public async Task<bool> ProductNameExistsAsync(
        string productName,
        int? excludeProductId = null)
    {
        var normalizedName = productName.ToLower();

        return await _context.LoanProducts
            .AnyAsync(p =>
                p.ProductName.ToLower() == normalizedName &&
                (!excludeProductId.HasValue || p.ProductId != excludeProductId.Value));
    }

    public async Task AddAsync(LoanProduct product)
    {
        await _context.LoanProducts.AddAsync(product);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
