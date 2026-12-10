using System.Security.Claims;
using E_Commerce_Application_Revision.DTOs.Order;
using E_Commerce_Application_Revision.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace E_Commerce_Application_Revision.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize]
public class OrderController(IOrderService orderService) : ControllerBase
{
    [HttpPost("checkout")]
    public async Task<ActionResult<CheckoutResponse>> Checkout(CheckoutRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized(new { message = "The authentication token is invalid." });
        }

        try
        {
            return Created(string.Empty, await orderService.CheckoutAsync(userId, request));
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(new { message = exception.Message });
        }
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<OrderResponse>>> GetOrders()
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized(new { message = "The authentication token is invalid." });
        }

        return Ok(await orderService.GetUserOrdersAsync(userId));
    }

    [HttpGet("{orderId:int}")]
    public async Task<ActionResult<OrderResponse>> GetOrder(int orderId)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized(new { message = "The authentication token is invalid." });
        }

        var order = await orderService.GetOrderByIdAsync(userId, orderId);
        return order is null
            ? NotFound(new { message = "The order was not found." })
            : Ok(order);
    }

    private bool TryGetUserId(out int userId)
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(userIdValue, out userId) && userId > 0;
    }
}
