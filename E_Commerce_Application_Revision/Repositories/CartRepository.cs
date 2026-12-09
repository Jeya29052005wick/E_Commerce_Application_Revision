using E_Commerce_Application_Revision.Data;
using E_Commerce_Application_Revision.Interfaces.Repositories;
using E_Commerce_Application_Revision.Models;
using Microsoft.EntityFrameworkCore;

namespace E_Commerce_Application_Revision.Repositories;

public class CartRepository(ApplicationDbContext context) : ICartRepository
{
    public async Task<Cart?> GetByUserIdAsync(int userId, bool asNoTracking = true)
    {
        IQueryable<Cart> query = context.Carts
            .Include(cart => cart.CartItems)
            .ThenInclude(cartItem => cartItem.Product)
            .Where(cart => cart.UserId == userId);

        if (asNoTracking)
        {
            query = query.AsNoTracking();
        }

        return await query.FirstOrDefaultAsync();
    }

    public async Task<CartItem?> GetItemByIdAsync(int userId, int cartItemId)
    {
        return await context.CartItems
            .Include(cartItem => cartItem.Cart)
            .Include(cartItem => cartItem.Product)
            .FirstOrDefaultAsync(cartItem =>
                cartItem.CartItemId == cartItemId
                && cartItem.Cart.UserId == userId);
    }

    public async Task AddCartAsync(Cart cart)
    {
        await context.Carts.AddAsync(cart);
    }

    public async Task AddCartItemAsync(CartItem cartItem)
    {
        await context.CartItems.AddAsync(cartItem);
    }

    public Task UpdateCartItemAsync(CartItem cartItem)
    {
        context.CartItems.Update(cartItem);
        return Task.CompletedTask;
    }

    public Task RemoveCartItemAsync(CartItem cartItem)
    {
        context.CartItems.Remove(cartItem);
        return Task.CompletedTask;
    }

    public Task ClearCartAsync(Cart cart)
    {
        context.CartItems.RemoveRange(cart.CartItems);
        return Task.CompletedTask;
    }

    public Task<int> SaveChangesAsync()
    {
        return context.SaveChangesAsync();
    }
}
