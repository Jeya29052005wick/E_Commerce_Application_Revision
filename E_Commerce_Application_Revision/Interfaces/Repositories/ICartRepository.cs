using E_Commerce_Application_Revision.Models;

namespace E_Commerce_Application_Revision.Interfaces.Repositories;

public interface ICartRepository
{
    Task<Cart?> GetByUserIdAsync(int userId, bool asNoTracking = true);

    Task<CartItem?> GetItemByIdAsync(int userId, int cartItemId);

    Task AddCartAsync(Cart cart);

    Task AddCartItemAsync(CartItem cartItem);

    Task UpdateCartItemAsync(CartItem cartItem);

    Task RemoveCartItemAsync(CartItem cartItem);

    Task ClearCartAsync(Cart cart);

    Task<int> SaveChangesAsync();
}
