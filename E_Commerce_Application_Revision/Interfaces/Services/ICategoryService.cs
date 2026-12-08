using E_Commerce_Application_Revision.DTOs.Category;

namespace E_Commerce_Application_Revision.Interfaces.Services;

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryResponseDto>> GetAllCategoriesAsync();

    Task<CategoryResponseDto?> GetCategoryByIdAsync(int id);

    Task<CategoryResponseDto> CreateCategoryAsync(CategoryCreateDto dto);

    Task<CategoryResponseDto?> UpdateCategoryAsync(int id, CategoryUpdateDto dto);

    Task<bool> DeleteCategoryAsync(int id);
}
