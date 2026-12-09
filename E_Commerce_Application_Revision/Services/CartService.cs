using E_Commerce_Application_Revision.DTOs.Cart;
using E_Commerce_Application_Revision.Interfaces.Repositories;
using E_Commerce_Application_Revision.Interfaces.Services;
using E_Commerce_Application_Revision.Models;

namespace E_Commerce_Application_Revision.Services;

public class CartService(
    ICartRepository cartRepository,
    IProductRepository productRepository) : ICartService
{
    public async Task<CartResponse> GetCartAsync(int userId)
    {
        var cart = await cartRepository.GetByUserIdAsync(userId);
        return cart is null ? CreateEmptyCartResponse(userId) : MapToResponse(cart);
    }

    public async Task<CartResponse> AddItemAsync(int userId, AddCartItemRequest request)
    {
        ValidateQuantity(request.Quantity);

        var product = await productRepository.GetByIdAsync(request.ProductId);
        ValidateProduct(product);

        var cart = await cartRepository.GetByUserIdAsync(userId, asNoTracking: false);
        if (cart is null)
        {
            cart = new Cart
            {
                UserId = userId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            var newCartItem = CreateCartItem(cart, product!, request.Quantity);
            cart.CartItems.Add(newCartItem);
            await cartRepository.AddCartAsync(cart);
        }
        else
        {
            var existingItem = cart.CartItems.FirstOrDefault(
                cartItem => cartItem.ProductId == request.ProductId);

            if (existingItem is null)
            {
                existingItem = CreateCartItem(cart, product!, request.Quantity);
                cart.CartItems.Add(existingItem);
                await cartRepository.AddCartItemAsync(existingItem);
            }
            else
            {
                if (existingItem.Quantity > int.MaxValue - request.Quantity)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(request.Quantity),
                        "The resulting cart quantity is too large.");
                }

                existingItem.Quantity += request.Quantity;
                existingItem.UnitPrice = product!.Price;
                await cartRepository.UpdateCartItemAsync(existingItem);
            }

            cart.UpdatedAt = DateTime.UtcNow;
        }

        await cartRepository.SaveChangesAsync();
        return MapToResponse(cart);
    }

    public async Task<CartResponse?> UpdateItemAsync(
        int userId,
        int cartItemId,
        UpdateCartItemRequest request)
    {
        ValidateQuantity(request.Quantity);

        var cartItem = await cartRepository.GetItemByIdAsync(userId, cartItemId);
        if (cartItem is null)
        {
            return null;
        }

        cartItem.Quantity = request.Quantity;
        cartItem.Cart.UpdatedAt = DateTime.UtcNow;

        await cartRepository.UpdateCartItemAsync(cartItem);
        await cartRepository.SaveChangesAsync();

        return await GetCartAsync(userId);
    }

    public async Task<bool> RemoveItemAsync(int userId, int cartItemId)
    {
        var cartItem = await cartRepository.GetItemByIdAsync(userId, cartItemId);
        if (cartItem is null)
        {
            return false;
        }

        cartItem.Cart.UpdatedAt = DateTime.UtcNow;
        await cartRepository.RemoveCartItemAsync(cartItem);
        await cartRepository.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ClearCartAsync(int userId)
    {
        var cart = await cartRepository.GetByUserIdAsync(userId, asNoTracking: false);
        if (cart is null)
        {
            return false;
        }

        cart.UpdatedAt = DateTime.UtcNow;
        await cartRepository.ClearCartAsync(cart);
        await cartRepository.SaveChangesAsync();
        return true;
    }

    private static CartItem CreateCartItem(Cart cart, Product product, int quantity)
    {
        return new CartItem
        {
            Cart = cart,
            Product = product,
            ProductId = product.ProductId,
            Quantity = quantity,
            UnitPrice = product.Price,
            AddedAt = DateTime.UtcNow
        };
    }

    private static void ValidateQuantity(int quantity)
    {
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(quantity),
                "Quantity must be greater than zero.");
        }
    }

    private static void ValidateProduct(Product? product)
    {
        if (product is null)
        {
            throw new KeyNotFoundException("The specified product was not found.");
        }

        if (!product.IsActive)
        {
            throw new InvalidOperationException("The specified product is not available.");
        }
    }

    private static CartResponse MapToResponse(Cart cart)
    {
        var items = cart.CartItems
            .Select(MapItemToResponse)
            .ToList();

        return new CartResponse
        {
            CartId = cart.CartId,
            UserId = cart.UserId,
            Items = items,
            Total = items.Sum(item => item.Subtotal),
            CreatedAt = cart.CreatedAt,
            UpdatedAt = cart.UpdatedAt
        };
    }

    private static CartItemResponse MapItemToResponse(CartItem cartItem)
    {
        return new CartItemResponse
        {
            CartItemId = cartItem.CartItemId,
            ProductId = cartItem.ProductId,
            ProductName = cartItem.Product?.Name ?? string.Empty,
            Quantity = cartItem.Quantity,
            UnitPrice = cartItem.UnitPrice,
            Subtotal = cartItem.UnitPrice * cartItem.Quantity
        };
    }

    private static CartResponse CreateEmptyCartResponse(int userId)
    {
        return new CartResponse
        {
            UserId = userId,
            Items = Array.Empty<CartItemResponse>(),
            Total = 0
        };
    }
}
