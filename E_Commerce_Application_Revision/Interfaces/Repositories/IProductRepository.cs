using E_Commerce_Application_Revision.Models;

namespace E_Commerce_Application_Revision.Interfaces.Repositories;

public interface IProductRepository
{
    Task<IReadOnlyList<Product>> GetAllAsync();

    Task<Product?> GetByIdAsync(int id);

    Task<Product?> GetByNameAsync(string name);

    Task<IReadOnlyList<Product>> GetByCategoryIdAsync(int categoryId);

    Task AddAsync(Product product);

    Task UpdateAsync(Product product);

    Task DeleteAsync(Product product);

    Task<int> SaveChangesAsync();
}
