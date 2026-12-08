using E_Commerce_Application_Revision.Models;

namespace E_Commerce_Application_Revision.Interfaces.Repositories;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(int id);

    Task<User?> GetByEmailAsync(string email);

    Task<bool> EmailExistsAsync(string email);

    Task AddAsync(User user);

    Task<int> SaveChangesAsync();
}
