using E_Commerce_Application_Revision.DTOs.Cart;
using E_Commerce_Application_Revision.Interfaces.Repositories;
using E_Commerce_Application_Revision.Models;
using E_Commerce_Application_Revision.Services;
using Moq;

namespace E_Commerce_Application_Revision.Tests.Services;

public class CartServiceTests
{
    private readonly Mock<ICartRepository> cartRepository = new();
    private readonly Mock<IProductRepository> productRepository = new();
    private readonly CartService service;

    public CartServiceTests()
    {
        service = new CartService(cartRepository.Object, productRepository.Object);
    }

    [Fact]
    public async Task GetCartAsync_WhenCartDoesNotExist_ReturnsEmptyCart()
    {
        cartRepository
            .Setup(repository => repository.GetByUserIdAsync(7, true))
            .ReturnsAsync((Cart?)null);

        var result = await service.GetCartAsync(7);

        Assert.Equal(7, result.UserId);
        Assert.Empty(result.Items);
        Assert.Equal(0, result.Total);
    }

    [Fact]
    public async Task GetCartAsync_ReturnsItemsAndCalculatedTotal()
    {
        var cart = TestData.Cart(10, 7);
        cart.CartItems.Add(TestData.CartItem(20, 10, 3, 12.50m, "Keyboard"));
        cart.CartItems.Add(TestData.CartItem(21, 10, 2, 5m, "Mouse"));
        cartRepository
            .Setup(repository => repository.GetByUserIdAsync(7, true))
            .ReturnsAsync(cart);

        var result = await service.GetCartAsync(7);

        Assert.Equal(2, result.Items.Count);
        Assert.Equal(47.50m, result.Total);
        Assert.Equal(37.50m, result.Items.Single(item => item.ProductName == "Keyboard").Subtotal);
    }

    [Fact]
    public async Task AddItemAsync_WhenCartDoesNotExist_CreatesCartWithDatabasePrice()
    {
        var product = TestData.Product(3, "Keyboard", 25m);
        productRepository.Setup(repository => repository.GetByIdAsync(3)).ReturnsAsync(product);
        cartRepository
            .Setup(repository => repository.GetByUserIdAsync(7, false))
            .ReturnsAsync((Cart?)null);
        cartRepository
            .Setup(repository => repository.AddCartAsync(It.IsAny<Cart>()))
            .Callback<Cart>(cart => cart.CartId = 10)
            .Returns(Task.CompletedTask);
        cartRepository.Setup(repository => repository.SaveChangesAsync()).ReturnsAsync(1);

        var result = await service.AddItemAsync(7, new AddCartItemRequest
        {
            ProductId = 3,
            Quantity = 2
        });

        Assert.Equal(10, result.CartId);
        var item = Assert.Single(result.Items);
        Assert.Equal(25m, item.UnitPrice);
        Assert.Equal(50m, item.Subtotal);
        cartRepository.Verify(repository => repository.AddCartAsync(
            It.Is<Cart>(cart => cart.UserId == 7 && cart.CartItems.Count == 1)), Times.Once);
    }

    [Fact]
    public async Task AddItemAsync_WhenProductAlreadyExists_IncreasesQuantity()
    {
        var product = TestData.Product(3, "Keyboard", 30m);
        var cart = TestData.Cart(10, 7);
        cart.CartItems.Add(TestData.CartItem(20, 10, 2, 25m, "Keyboard"));
        productRepository.Setup(repository => repository.GetByIdAsync(3)).ReturnsAsync(product);
        cartRepository
            .Setup(repository => repository.GetByUserIdAsync(7, false))
            .ReturnsAsync(cart);
        cartRepository.Setup(repository => repository.UpdateCartItemAsync(It.IsAny<CartItem>()))
            .Returns(Task.CompletedTask);
        cartRepository.Setup(repository => repository.SaveChangesAsync()).ReturnsAsync(1);

        var result = await service.AddItemAsync(7, new AddCartItemRequest
        {
            ProductId = 3,
            Quantity = 4
        });

        var item = Assert.Single(result.Items);
        Assert.Equal(6, item.Quantity);
        Assert.Equal(30m, item.UnitPrice);
        cartRepository.Verify(repository => repository.UpdateCartItemAsync(
            It.Is<CartItem>(cartItem => cartItem.Quantity == 6)), Times.Once);
    }

    [Fact]
    public async Task AddItemAsync_WhenQuantityIsInvalid_Throws()
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.AddItemAsync(7,
            new AddCartItemRequest { ProductId = 3, Quantity = 0 }));

        productRepository.Verify(repository => repository.GetByIdAsync(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task AddItemAsync_WhenProductDoesNotExist_ThrowsNotFound()
    {
        productRepository
            .Setup(repository => repository.GetByIdAsync(3))
            .ReturnsAsync((Product?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.AddItemAsync(7,
            new AddCartItemRequest { ProductId = 3, Quantity = 1 }));
    }

    [Fact]
    public async Task AddItemAsync_WhenProductIsInactive_ThrowsConflict()
    {
        productRepository
            .Setup(repository => repository.GetByIdAsync(3))
            .ReturnsAsync(TestData.Product(3, "Keyboard", 25m, isActive: false));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.AddItemAsync(7,
            new AddCartItemRequest { ProductId = 3, Quantity = 1 }));
    }

    [Fact]
    public async Task UpdateItemAsync_WhenOwnedItemExists_UpdatesQuantityAndReturnsCart()
    {
        var cart = TestData.Cart(10, 7);
        var cartItem = TestData.CartItem(20, 10, 1, 25m, "Keyboard");
        cartItem.Cart = cart;
        cart.CartItems.Add(cartItem);
        cartRepository
            .Setup(repository => repository.GetItemByIdAsync(7, 20))
            .ReturnsAsync(cartItem);
        cartRepository
            .Setup(repository => repository.GetByUserIdAsync(7, true))
            .ReturnsAsync(cart);
        cartRepository.Setup(repository => repository.UpdateCartItemAsync(cartItem))
            .Returns(Task.CompletedTask);
        cartRepository.Setup(repository => repository.SaveChangesAsync()).ReturnsAsync(1);

        var result = await service.UpdateItemAsync(7, 20, new UpdateCartItemRequest { Quantity = 5 });

        Assert.NotNull(result);
        Assert.Equal(5, result.Items.Single().Quantity);
    }

    [Fact]
    public async Task UpdateItemAsync_WhenItemBelongsToAnotherUser_ReturnsNull()
    {
        cartRepository
            .Setup(repository => repository.GetItemByIdAsync(7, 20))
            .ReturnsAsync((CartItem?)null);

        var result = await service.UpdateItemAsync(7, 20, new UpdateCartItemRequest { Quantity = 2 });

        Assert.Null(result);
        cartRepository.Verify(repository => repository.UpdateCartItemAsync(It.IsAny<CartItem>()), Times.Never);
    }

    [Fact]
    public async Task RemoveItemAsync_WhenOwnedItemExists_RemovesItem()
    {
        var cart = TestData.Cart(10, 7);
        var cartItem = TestData.CartItem(20, 10, 1, 25m, "Keyboard");
        cartItem.Cart = cart;
        cartRepository
            .Setup(repository => repository.GetItemByIdAsync(7, 20))
            .ReturnsAsync(cartItem);
        cartRepository.Setup(repository => repository.RemoveCartItemAsync(cartItem))
            .Returns(Task.CompletedTask);
        cartRepository.Setup(repository => repository.SaveChangesAsync()).ReturnsAsync(1);

        var result = await service.RemoveItemAsync(7, 20);

        Assert.True(result);
        cartRepository.Verify(repository => repository.RemoveCartItemAsync(cartItem), Times.Once);
    }

    [Fact]
    public async Task ClearCartAsync_WhenCartExists_RemovesAllItems()
    {
        var cart = TestData.Cart(10, 7);
        cart.CartItems.Add(TestData.CartItem(20, 10, 1, 25m, "Keyboard"));
        cartRepository
            .Setup(repository => repository.GetByUserIdAsync(7, false))
            .ReturnsAsync(cart);
        cartRepository.Setup(repository => repository.ClearCartAsync(cart)).Returns(Task.CompletedTask);
        cartRepository.Setup(repository => repository.SaveChangesAsync()).ReturnsAsync(1);

        var result = await service.ClearCartAsync(7);

        Assert.True(result);
        cartRepository.Verify(repository => repository.ClearCartAsync(cart), Times.Once);
    }

    private static class TestData
    {
        public static Cart Cart(int cartId, int userId)
        {
            return new Cart
            {
                CartId = cartId,
                UserId = userId,
                CreatedAt = DateTime.UtcNow.AddMinutes(-5),
                UpdatedAt = DateTime.UtcNow
            };
        }

        public static CartItem CartItem(
            int cartItemId,
            int cartId,
            int quantity,
            decimal unitPrice,
            string productName)
        {
            return new CartItem
            {
                CartItemId = cartItemId,
                CartId = cartId,
                ProductId = 3,
                Quantity = quantity,
                UnitPrice = unitPrice,
                AddedAt = DateTime.UtcNow,
                Product = Product(3, productName, unitPrice)
            };
        }

        public static Product Product(
            int productId,
            string name,
            decimal price,
            bool isActive = true)
        {
            return new Product
            {
                ProductId = productId,
                Name = name,
                Price = price,
                StockQuantity = 10,
                CategoryId = 1,
                IsActive = isActive
            };
        }
    }
}
