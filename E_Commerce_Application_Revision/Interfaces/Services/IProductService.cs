using E_Commerce_Application_Revision.DTOs.Product;

namespace E_Commerce_Application_Revision.Interfaces.Services;

public interface IProductService
{
    Task<IReadOnlyList<ProductResponseDto>> GetAllProductsAsync();

    Task<ProductResponseDto?> GetProductByIdAsync(int id);

    Task<IReadOnlyList<ProductResponseDto>> GetProductsByCategoryAsync(int categoryId);

    Task<ProductResponseDto> CreateProductAsync(ProductCreateDto dto);

    Task<ProductResponseDto?> UpdateProductAsync(int id, ProductUpdateDto dto);

    Task<bool> DeleteProductAsync(int id);
}
