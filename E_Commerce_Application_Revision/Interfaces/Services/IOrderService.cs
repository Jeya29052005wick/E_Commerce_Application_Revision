using E_Commerce_Application_Revision.DTOs.Order;

namespace E_Commerce_Application_Revision.Interfaces.Services;

public interface IOrderService
{
    Task<CheckoutResponse> CheckoutAsync(int userId, CheckoutRequest request);

    Task<IReadOnlyList<OrderResponse>> GetUserOrdersAsync(int userId);

    Task<OrderResponse?> GetOrderByIdAsync(int userId, int orderId);
}
