using E_Commerce_Application_Revision.Data;
using E_Commerce_Application_Revision.Interfaces.Repositories;
using E_Commerce_Application_Revision.Models;
using Microsoft.EntityFrameworkCore;

namespace E_Commerce_Application_Revision.Repositories;

public class CategoryRepository(ApplicationDbContext context) : ICategoryRepository
{
    public async Task<IReadOnlyList<Category>> GetAllAsync()
    {
        return await context.Categories
            .AsNoTracking()
            .OrderBy(category => category.Name)
            .ToListAsync();
    }

    public async Task<Category?> GetByIdAsync(int id)
    {
        return await context.Categories
            .AsNoTracking()
            .FirstOrDefaultAsync(category => category.CategoryId == id);
    }

    public async Task<Category?> GetByNameAsync(string name)
    {
        return await context.Categories
            .AsNoTracking()
            .FirstOrDefaultAsync(category => category.Name == name);
    }

    public async Task AddAsync(Category category)
    {
        await context.Categories.AddAsync(category);
    }

    public Task UpdateAsync(Category category)
    {
        context.Categories.Update(category);
        return Task.CompletedTask;
    }

    public async Task DeleteAsync(Category category)
    {
        var hasProducts = await context.Products
            .AnyAsync(product => product.CategoryId == category.CategoryId);

        if (hasProducts)
        {
            throw new InvalidOperationException("A category with associated products cannot be deleted.");
        }

        context.Categories.Remove(category);
    }

    public Task<int> SaveChangesAsync()
    {
        return context.SaveChangesAsync();
    }
}
