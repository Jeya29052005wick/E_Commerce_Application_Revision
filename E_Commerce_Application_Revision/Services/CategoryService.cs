using E_Commerce_Application_Revision.DTOs.Category;
using E_Commerce_Application_Revision.Interfaces.Repositories;
using E_Commerce_Application_Revision.Interfaces.Services;
using E_Commerce_Application_Revision.Models;

namespace E_Commerce_Application_Revision.Services;

public class CategoryService(ICategoryRepository categoryRepository) : ICategoryService
{
    public async Task<IReadOnlyList<CategoryResponseDto>> GetAllCategoriesAsync()
    {
        var categories = await categoryRepository.GetAllAsync();
        return categories.Select(MapToResponse).ToList();
    }

    public async Task<CategoryResponseDto?> GetCategoryByIdAsync(int id)
    {
        var category = await categoryRepository.GetByIdAsync(id);
        return category is null ? null : MapToResponse(category);
    }

    public async Task<CategoryResponseDto> CreateCategoryAsync(CategoryCreateDto dto)
    {
        ValidateName(dto.Name);

        var name = dto.Name.Trim();
        if (await categoryRepository.GetByNameAsync(name) is not null)
        {
            throw new InvalidOperationException("A category with the same name already exists.");
        }

        var category = new Category
        {
            Name = name,
            Description = dto.Description,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await categoryRepository.AddAsync(category);
        await categoryRepository.SaveChangesAsync();
        return MapToResponse(category);
    }

    public async Task<CategoryResponseDto?> UpdateCategoryAsync(int id, CategoryUpdateDto dto)
    {
        ValidateName(dto.Name);

        var category = await categoryRepository.GetByIdAsync(id);
        if (category is null)
        {
            return null;
        }

        var name = dto.Name.Trim();
        var existingCategory = await categoryRepository.GetByNameAsync(name);
        if (existingCategory is not null && existingCategory.CategoryId != id)
        {
            throw new InvalidOperationException("A category with the same name already exists.");
        }

        category.Name = name;
        category.Description = dto.Description;
        category.IsActive = dto.IsActive;

        await categoryRepository.UpdateAsync(category);
        await categoryRepository.SaveChangesAsync();
        return MapToResponse(category);
    }

    public async Task<bool> DeleteCategoryAsync(int id)
    {
        var category = await categoryRepository.GetByIdAsync(id);
        if (category is null)
        {
            return false;
        }

        await categoryRepository.DeleteAsync(category);
        await categoryRepository.SaveChangesAsync();
        return true;
    }

    private static void ValidateName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Category name is required.", nameof(name));
        }
    }

    private static CategoryResponseDto MapToResponse(Category category)
    {
        return new CategoryResponseDto
        {
            CategoryId = category.CategoryId,
            Name = category.Name,
            Description = category.Description,
            IsActive = category.IsActive,
            CreatedAt = category.CreatedAt
        };
    }
}
