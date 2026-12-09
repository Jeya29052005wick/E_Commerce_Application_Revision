using E_Commerce_Application_Revision.DTOs.Cart;

namespace E_Commerce_Application_Revision.Interfaces.Services;

public interface ICartService
{
    Task<CartResponse> GetCartAsync(int userId);

    Task<CartResponse> AddItemAsync(int userId, AddCartItemRequest request);

    Task<CartResponse?> UpdateItemAsync(int userId, int cartItemId, UpdateCartItemRequest request);

    Task<bool> RemoveItemAsync(int userId, int cartItemId);

    Task<bool> ClearCartAsync(int userId);
}
