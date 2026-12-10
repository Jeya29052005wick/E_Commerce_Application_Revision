using E_Commerce_Application_Revision.Models;

namespace E_Commerce_Application_Revision.Interfaces.Repositories;

public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(int userId, int orderId);

    Task<IReadOnlyList<Order>> GetByUserIdAsync(int userId);

    Task<bool> BelongsToUserAsync(int userId, int orderId);

    Task AddAsync(Order order);

    Task SaveOrderAndClearCartAsync(Order order, Cart cart);

    Task<int> SaveChangesAsync();
}
