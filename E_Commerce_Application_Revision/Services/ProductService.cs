using E_Commerce_Application_Revision.DTOs.Product;
using E_Commerce_Application_Revision.Interfaces.Repositories;
using E_Commerce_Application_Revision.Interfaces.Services;
using E_Commerce_Application_Revision.Models;

namespace E_Commerce_Application_Revision.Services;

public class ProductService(
    IProductRepository productRepository,
    ICategoryRepository categoryRepository) : IProductService
{
    public async Task<IReadOnlyList<ProductResponseDto>> GetAllProductsAsync()
    {
        var products = await productRepository.GetAllAsync();
        return products.Select(MapToResponse).ToList();
    }

    public async Task<ProductResponseDto?> GetProductByIdAsync(int id)
    {
        var product = await productRepository.GetByIdAsync(id);
        return product is null ? null : MapToResponse(product);
    }

    public async Task<IReadOnlyList<ProductResponseDto>> GetProductsByCategoryAsync(int categoryId)
    {
        var products = await productRepository.GetByCategoryIdAsync(categoryId);
        return products.Select(MapToResponse).ToList();
    }

    public async Task<ProductResponseDto> CreateProductAsync(ProductCreateDto dto)
    {
        ValidateProduct(dto.Name, dto.Price, dto.StockQuantity);

        var name = dto.Name.Trim();
        if (await productRepository.GetByNameAsync(name) is not null)
        {
            throw new InvalidOperationException("A product with the same name already exists.");
        }

        var category = await categoryRepository.GetByIdAsync(dto.CategoryId);
        if (category is null)
        {
            throw new KeyNotFoundException("The specified category was not found.");
        }

        var product = new Product
        {
            Name = name,
            Description = dto.Description,
            Price = dto.Price,
            StockQuantity = dto.StockQuantity,
            CategoryId = dto.CategoryId,
            Category = category,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await productRepository.AddAsync(product);
        await productRepository.SaveChangesAsync();
        return MapToResponse(product);
    }

    public async Task<ProductResponseDto?> UpdateProductAsync(int id, ProductUpdateDto dto)
    {
        ValidateProduct(dto.Name, dto.Price, dto.StockQuantity);

        var product = await productRepository.GetByIdAsync(id);
        if (product is null)
        {
            return null;
        }

        var name = dto.Name.Trim();
        var existingProduct = await productRepository.GetByNameAsync(name);
        if (existingProduct is not null && existingProduct.ProductId != id)
        {
            throw new InvalidOperationException("A product with the same name already exists.");
        }

        var category = await categoryRepository.GetByIdAsync(dto.CategoryId);
        if (category is null)
        {
            throw new KeyNotFoundException("The specified category was not found.");
        }

        product.Name = name;
        product.Description = dto.Description;
        product.Price = dto.Price;
        product.StockQuantity = dto.StockQuantity;
        product.CategoryId = dto.CategoryId;
        product.Category = category;
        product.IsActive = dto.IsActive;

        await productRepository.UpdateAsync(product);
        await productRepository.SaveChangesAsync();
        return MapToResponse(product);
    }

    public async Task<bool> DeleteProductAsync(int id)
    {
        var product = await productRepository.GetByIdAsync(id);
        if (product is null)
        {
            return false;
        }

        await productRepository.DeleteAsync(product);
        await productRepository.SaveChangesAsync();
        return true;
    }

    private static void ValidateProduct(string? name, decimal price, int stockQuantity)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Product name is required.", nameof(name));
        }

        if (price <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(price), "Price must be greater than zero.");
        }

        if (stockQuantity < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(stockQuantity),
                "Stock quantity cannot be negative.");
        }
    }

    private static ProductResponseDto MapToResponse(Product product)
    {
        return new ProductResponseDto
        {
            ProductId = product.ProductId,
            Name = product.Name,
            Description = product.Description,
            Price = product.Price,
            StockQuantity = product.StockQuantity,
            CategoryId = product.CategoryId,
            CategoryName = product.Category?.Name ?? string.Empty,
            IsActive = product.IsActive,
            CreatedAt = product.CreatedAt
        };
    }
}
