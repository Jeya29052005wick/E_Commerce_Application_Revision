using E_Commerce_Application_Revision.Data;
using E_Commerce_Application_Revision.Interfaces.Repositories;
using E_Commerce_Application_Revision.Models;
using Microsoft.EntityFrameworkCore;

namespace E_Commerce_Application_Revision.Repositories;

public class OrderRepository(ApplicationDbContext context) : IOrderRepository
{
    public async Task<Order?> GetByIdAsync(int userId, int orderId)
    {
        return await context.Orders
            .AsNoTracking()
            .Include(order => order.OrderItems)
            .FirstOrDefaultAsync(order =>
                order.OrderId == orderId
                && order.UserId == userId);
    }

    public async Task<IReadOnlyList<Order>> GetByUserIdAsync(int userId)
    {
        return await context.Orders
            .AsNoTracking()
            .Include(order => order.OrderItems)
            .Where(order => order.UserId == userId)
            .OrderByDescending(order => order.OrderDate)
            .ToListAsync();
    }

    public Task<bool> BelongsToUserAsync(int userId, int orderId)
    {
        return context.Orders.AnyAsync(order =>
            order.OrderId == orderId
            && order.UserId == userId);
    }

    public async Task AddAsync(Order order)
    {
        await context.Orders.AddAsync(order);
    }

    public async Task SaveOrderAndClearCartAsync(Order order, Cart cart)
    {
        await using var transaction = await context.Database.BeginTransactionAsync();

        try
        {
            await context.Orders.AddAsync(order);
            context.CartItems.RemoveRange(cart.CartItems);
            cart.UpdatedAt = DateTime.UtcNow;

            await context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public Task<int> SaveChangesAsync()
    {
        return context.SaveChangesAsync();
    }
}
