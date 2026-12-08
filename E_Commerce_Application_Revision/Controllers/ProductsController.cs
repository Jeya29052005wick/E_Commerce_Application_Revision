using E_Commerce_Application_Revision.DTOs.Product;
using E_Commerce_Application_Revision.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace E_Commerce_Application_Revision.Controllers;

[ApiController]
[Route("api/products")]
public class ProductsController(IProductService productService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProductResponseDto>>> GetAll()
    {
        return Ok(await productService.GetAllProductsAsync());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductResponseDto>> GetById(int id)
    {
        var product = await productService.GetProductByIdAsync(id);
        return product is null ? NotFound() : Ok(product);
    }

    [HttpGet("category/{categoryId:int}")]
    public async Task<ActionResult<IReadOnlyList<ProductResponseDto>>> GetByCategory(int categoryId)
    {
        return Ok(await productService.GetProductsByCategoryAsync(categoryId));
    }

    [HttpPost]
    public async Task<ActionResult<ProductResponseDto>> Create(ProductCreateDto dto)
    {
        try
        {
            var product = await productService.CreateProductAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = product.ProductId }, product);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { message = exception.Message });
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { message = exception.Message });
        }
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ProductResponseDto>> Update(int id, ProductUpdateDto dto)
    {
        try
        {
            var product = await productService.UpdateProductAsync(id, dto);
            return product is null ? NotFound() : Ok(product);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { message = exception.Message });
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { message = exception.Message });
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        return await productService.DeleteProductAsync(id)
            ? NoContent()
            : NotFound();
    }
}
