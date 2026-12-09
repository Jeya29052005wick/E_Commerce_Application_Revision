using System.Security.Claims;
using E_Commerce_Application_Revision.DTOs.Cart;
using E_Commerce_Application_Revision.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace E_Commerce_Application_Revision.Controllers;

[ApiController]
[Route("api/cart")]
[Authorize]
public class CartController(ICartService cartService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<CartResponse>> GetCart()
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized(new { message = "The authentication token is invalid." });
        }

        return Ok(await cartService.GetCartAsync(userId));
    }

    [HttpPost("items")]
    public async Task<ActionResult<CartResponse>> AddItem(AddCartItemRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized(new { message = "The authentication token is invalid." });
        }

        try
        {
            return Ok(await cartService.AddItemAsync(userId, request));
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

    [HttpPut("items/{cartItemId:int}")]
    public async Task<ActionResult<CartResponse>> UpdateItem(
        int cartItemId,
        UpdateCartItemRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized(new { message = "The authentication token is invalid." });
        }

        try
        {
            var cart = await cartService.UpdateItemAsync(userId, cartItemId, request);
            return cart is null
                ? NotFound(new { message = "The cart item was not found." })
                : Ok(cart);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
    }

    [HttpDelete("items/{cartItemId:int}")]
    public async Task<IActionResult> RemoveItem(int cartItemId)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized(new { message = "The authentication token is invalid." });
        }

        var removed = await cartService.RemoveItemAsync(userId, cartItemId);
        return removed
            ? NoContent()
            : NotFound(new { message = "The cart item was not found." });
    }

    [HttpDelete]
    public async Task<IActionResult> ClearCart()
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized(new { message = "The authentication token is invalid." });
        }

        var cleared = await cartService.ClearCartAsync(userId);
        return cleared
            ? NoContent()
            : NotFound(new { message = "The cart was not found." });
    }

    private bool TryGetUserId(out int userId)
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(userIdValue, out userId) && userId > 0;
    }
}
