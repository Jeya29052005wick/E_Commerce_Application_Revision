using E_Commerce_Application_Revision.Data;
using E_Commerce_Application_Revision.Interfaces.Repositories;
using E_Commerce_Application_Revision.Models;
using Microsoft.EntityFrameworkCore;

namespace E_Commerce_Application_Revision.Repositories;

public class ProductRepository(ApplicationDbContext context) : IProductRepository
{
    public async Task<IReadOnlyList<Product>> GetAllAsync()
    {
        return await context.Products
            .Include(product => product.Category)
            .AsNoTracking()
            .OrderBy(product => product.Name)
            .ToListAsync();
    }

    public async Task<Product?> GetByIdAsync(int id)
    {
        return await context.Products
            .Include(product => product.Category)
            .AsNoTracking()
            .FirstOrDefaultAsync(product => product.ProductId == id);
    }

    public async Task<Product?> GetByNameAsync(string name)
    {
        return await context.Products
            .Include(product => product.Category)
            .AsNoTracking()
            .FirstOrDefaultAsync(product => product.Name == name);
    }

    public async Task<IReadOnlyList<Product>> GetByCategoryIdAsync(int categoryId)
    {
        return await context.Products
            .Include(product => product.Category)
            .AsNoTracking()
            .Where(product => product.CategoryId == categoryId)
            .OrderBy(product => product.Name)
            .ToListAsync();
    }

    public async Task AddAsync(Product product)
    {
        await context.Products.AddAsync(product);
    }

    public Task UpdateAsync(Product product)
    {
        context.Products.Update(product);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Product product)
    {
        context.Products.Remove(product);
        return Task.CompletedTask;
    }

    public Task<int> SaveChangesAsync()
    {
        return context.SaveChangesAsync();
    }
}
