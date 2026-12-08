using E_Commerce_Application_Revision.DTOs.Product;
using E_Commerce_Application_Revision.Interfaces.Repositories;
using E_Commerce_Application_Revision.Models;
using E_Commerce_Application_Revision.Services;
using Moq;

namespace E_Commerce_Application_Revision.Tests.Services;

public class ProductServiceTests
{
    private readonly Mock<IProductRepository> productRepository = new();
    private readonly Mock<ICategoryRepository> categoryRepository = new();
    private readonly ProductService service;

    public ProductServiceTests()
    {
        service = new ProductService(productRepository.Object, categoryRepository.Object);
    }

    [Fact]
    public async Task GetAllProductsAsync_ReturnsMappedProducts()
    {
        productRepository
            .Setup(repository => repository.GetAllAsync())
            .ReturnsAsync(new[] { TestData.Product(1, "Keyboard") });

        var result = await service.GetAllProductsAsync();

        var product = Assert.Single(result);
        Assert.Equal("Keyboard", product.Name);
        Assert.Equal("Electronics", product.CategoryName);
    }

    [Fact]
    public async Task GetProductByIdAsync_WhenFound_ReturnsMappedProduct()
    {
        productRepository
            .Setup(repository => repository.GetByIdAsync(1))
            .ReturnsAsync(TestData.Product(1, "Keyboard"));

        var result = await service.GetProductByIdAsync(1);

        Assert.NotNull(result);
        Assert.Equal(1, result.ProductId);
    }

    [Fact]
    public async Task CreateProductAsync_CreatesProduct()
    {
        var category = TestData.Category(1);
        productRepository
            .Setup(repository => repository.GetByNameAsync("Keyboard"))
            .ReturnsAsync((Product?)null);
        categoryRepository.Setup(repository => repository.GetByIdAsync(1)).ReturnsAsync(category);
        productRepository
            .Setup(repository => repository.AddAsync(It.IsAny<Product>()))
            .Returns(Task.CompletedTask);
        productRepository.Setup(repository => repository.SaveChangesAsync()).ReturnsAsync(1);

        var result = await service.CreateProductAsync(new ProductCreateDto
        {
            Name = "Keyboard",
            Price = 49.99m,
            StockQuantity = 10,
            CategoryId = 1
        });

        Assert.Equal("Keyboard", result.Name);
        Assert.Equal("Electronics", result.CategoryName);
    }

    [Fact]
    public async Task CreateProductAsync_WhenPriceIsInvalid_Throws()
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.CreateProductAsync(
            new ProductCreateDto { Name = "Keyboard", Price = 0, StockQuantity = 1, CategoryId = 1 }));
    }

    [Fact]
    public async Task CreateProductAsync_WhenStockIsNegative_Throws()
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.CreateProductAsync(
            new ProductCreateDto { Name = "Keyboard", Price = 1, StockQuantity = -1, CategoryId = 1 }));
    }

    [Fact]
    public async Task CreateProductAsync_WhenCategoryIsInvalid_Throws()
    {
        productRepository
            .Setup(repository => repository.GetByNameAsync("Keyboard"))
            .ReturnsAsync((Product?)null);
        categoryRepository
            .Setup(repository => repository.GetByIdAsync(1))
            .ReturnsAsync((Category?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.CreateProductAsync(
            new ProductCreateDto { Name = "Keyboard", Price = 1, StockQuantity = 1, CategoryId = 1 }));
    }

    [Fact]
    public async Task UpdateProductAsync_UpdatesProduct()
    {
        var product = TestData.Product(1, "Keyboard");
        var category = TestData.Category(2);
        productRepository.Setup(repository => repository.GetByIdAsync(1)).ReturnsAsync(product);
        productRepository
            .Setup(repository => repository.GetByNameAsync("Updated Keyboard"))
            .ReturnsAsync((Product?)null);
        categoryRepository.Setup(repository => repository.GetByIdAsync(2)).ReturnsAsync(category);
        productRepository.Setup(repository => repository.UpdateAsync(product)).Returns(Task.CompletedTask);
        productRepository.Setup(repository => repository.SaveChangesAsync()).ReturnsAsync(1);

        var result = await service.UpdateProductAsync(1, new ProductUpdateDto
        {
            Name = "Updated Keyboard",
            Price = 55,
            StockQuantity = 12,
            CategoryId = 2,
            IsActive = false
        });

        Assert.NotNull(result);
        Assert.Equal("Updated Keyboard", result.Name);
        Assert.Equal(2, result.CategoryId);
        Assert.False(result.IsActive);
    }

    [Fact]
    public async Task DeleteProductAsync_DeletesProduct()
    {
        var product = TestData.Product(1, "Keyboard");
        productRepository.Setup(repository => repository.GetByIdAsync(1)).ReturnsAsync(product);
        productRepository.Setup(repository => repository.DeleteAsync(product)).Returns(Task.CompletedTask);
        productRepository.Setup(repository => repository.SaveChangesAsync()).ReturnsAsync(1);

        var result = await service.DeleteProductAsync(1);

        Assert.True(result);
        productRepository.Verify(repository => repository.DeleteAsync(product), Times.Once);
    }

    private static class TestData
    {
        public static Category Category(int id)
        {
            return new Category { CategoryId = id, Name = "Electronics", IsActive = true };
        }

        public static Product Product(int id, string name)
        {
            return new Product
            {
                ProductId = id,
                Name = name,
                Price = 25,
                StockQuantity = 5,
                CategoryId = 1,
                Category = Category(1),
                IsActive = true
            };
        }
    }
}
