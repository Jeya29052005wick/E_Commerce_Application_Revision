namespace E_Commerce_Application_Revision.DTOs.Category;

public class CategoryUpdateDto
{
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsActive { get; set; }
}
