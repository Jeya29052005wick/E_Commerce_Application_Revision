using E_Commerce_Application_Revision.DTOs.Category;
using E_Commerce_Application_Revision.Interfaces.Repositories;
using E_Commerce_Application_Revision.Models;
using E_Commerce_Application_Revision.Services;
using Moq;

namespace E_Commerce_Application_Revision.Tests.Services;

public class CategoryServiceTests
{
    private readonly Mock<ICategoryRepository> categoryRepository = new();
    private readonly CategoryService service;

    public CategoryServiceTests()
    {
        service = new CategoryService(categoryRepository.Object);
    }

    [Fact]
    public async Task GetAllCategoriesAsync_ReturnsMappedCategories()
    {
        categoryRepository
            .Setup(repository => repository.GetAllAsync())
            .ReturnsAsync(new[] { TestData.Category(1, "Books") });

        var result = await service.GetAllCategoriesAsync();

        var category = Assert.Single(result);
        Assert.Equal("Books", category.Name);
    }

    [Fact]
    public async Task GetCategoryByIdAsync_WhenFound_ReturnsMappedCategory()
    {
        categoryRepository
            .Setup(repository => repository.GetByIdAsync(1))
            .ReturnsAsync(TestData.Category(1, "Books"));

        var result = await service.GetCategoryByIdAsync(1);

        Assert.NotNull(result);
        Assert.Equal(1, result.CategoryId);
    }

    [Fact]
    public async Task GetCategoryByIdAsync_WhenNotFound_ReturnsNull()
    {
        categoryRepository
            .Setup(repository => repository.GetByIdAsync(1))
            .ReturnsAsync((Category?)null);

        var result = await service.GetCategoryByIdAsync(1);

        Assert.Null(result);
    }

    [Fact]
    public async Task CreateCategoryAsync_CreatesCategory()
    {
        categoryRepository
            .Setup(repository => repository.GetByNameAsync("Books"))
            .ReturnsAsync((Category?)null);
        categoryRepository
            .Setup(repository => repository.AddAsync(It.IsAny<Category>()))
            .Returns(Task.CompletedTask);
        categoryRepository
            .Setup(repository => repository.SaveChangesAsync())
            .ReturnsAsync(1);

        var result = await service.CreateCategoryAsync(
            new CategoryCreateDto { Name = " Books ", Description = "Reading" });

        Assert.Equal("Books", result.Name);
        categoryRepository.Verify(repository => repository.AddAsync(
            It.Is<Category>(category => category.Name == "Books")), Times.Once);
    }

    [Fact]
    public async Task CreateCategoryAsync_WhenDuplicateName_Throws()
    {
        categoryRepository
            .Setup(repository => repository.GetByNameAsync("Books"))
            .ReturnsAsync(TestData.Category(1, "Books"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateCategoryAsync(
            new CategoryCreateDto { Name = "Books" }));
    }

    [Fact]
    public async Task UpdateCategoryAsync_UpdatesCategory()
    {
        var category = TestData.Category(1, "Books");
        categoryRepository.Setup(repository => repository.GetByIdAsync(1)).ReturnsAsync(category);
        categoryRepository
            .Setup(repository => repository.GetByNameAsync("Updated"))
            .ReturnsAsync((Category?)null);
        categoryRepository.Setup(repository => repository.UpdateAsync(category)).Returns(Task.CompletedTask);
        categoryRepository.Setup(repository => repository.SaveChangesAsync()).ReturnsAsync(1);

        var result = await service.UpdateCategoryAsync(1, new CategoryUpdateDto
        {
            Name = "Updated",
            IsActive = false
        });

        Assert.NotNull(result);
        Assert.Equal("Updated", result.Name);
        Assert.False(result.IsActive);
    }

    [Fact]
    public async Task DeleteCategoryAsync_DeletesCategory()
    {
        var category = TestData.Category(1, "Books");
        categoryRepository.Setup(repository => repository.GetByIdAsync(1)).ReturnsAsync(category);
        categoryRepository.Setup(repository => repository.DeleteAsync(category)).Returns(Task.CompletedTask);
        categoryRepository.Setup(repository => repository.SaveChangesAsync()).ReturnsAsync(1);

        var result = await service.DeleteCategoryAsync(1);

        Assert.True(result);
        categoryRepository.Verify(repository => repository.DeleteAsync(category), Times.Once);
    }

    private static class TestData
    {
        public static Category Category(int id, string name)
        {
            return new Category
            {
                CategoryId = id,
                Name = name,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
        }
    }
}
