using E_Commerce_Application_Revision.DTOs.Order;
using E_Commerce_Application_Revision.Interfaces.Repositories;
using E_Commerce_Application_Revision.Interfaces.Services;
using E_Commerce_Application_Revision.Models;

namespace E_Commerce_Application_Revision.Services;

public class OrderService(
    IOrderRepository orderRepository,
    ICartRepository cartRepository,
    IPaymentSimulator paymentSimulator) : IOrderService
{
    public async Task<CheckoutResponse> CheckoutAsync(int userId, CheckoutRequest request)
    {
        ValidateShippingAddress(request.ShippingAddress);
        var paymentMethod = ParsePaymentMethod(request.PaymentMethod);

        var cart = await cartRepository.GetByUserIdAsync(userId, asNoTracking: false);
        if (cart is null || cart.CartItems.Count == 0)
        {
            throw new InvalidOperationException("The cart does not exist or is empty.");
        }

        var orderItems = new List<OrderItem>();
        foreach (var cartItem in cart.CartItems)
        {
            if (cartItem.Quantity <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(cartItem.Quantity),
                    "Cart item quantities must be greater than zero.");
            }

            var product = cartItem.Product;
            if (product is null || !product.IsActive)
            {
                throw new InvalidOperationException(
                    "The cart contains a product that is no longer available.");
            }

            var subtotal = product.Price * cartItem.Quantity;
            orderItems.Add(new OrderItem
            {
                ProductId = product.ProductId,
                ProductName = product.Name,
                UnitPrice = product.Price,
                Quantity = cartItem.Quantity,
                Subtotal = subtotal
            });
        }

        var totalAmount = orderItems.Sum(orderItem => orderItem.Subtotal);
        var paymentResult = await paymentSimulator.ProcessAsync(paymentMethod, totalAmount);
        var isPaid = paymentResult.Status == PaymentStatus.Paid;
        var now = DateTime.UtcNow;

        var order = new Order
        {
            UserId = userId,
            OrderNumber = CreateOrderNumber(now),
            OrderDate = now,
            TotalAmount = totalAmount,
            OrderStatus = isPaid ? OrderStatus.Confirmed : OrderStatus.PaymentFailed,
            PaymentStatus = paymentResult.Status,
            PaymentMethod = paymentMethod,
            ShippingAddress = request.ShippingAddress.Trim(),
            CreatedAt = now,
            UpdatedAt = now,
            OrderItems = orderItems
        };

        if (isPaid)
        {
            await orderRepository.SaveOrderAndClearCartAsync(order, cart);
        }
        else
        {
            await orderRepository.AddAsync(order);
            await orderRepository.SaveChangesAsync();
        }

        return new CheckoutResponse
        {
            Order = MapToResponse(order),
            Payment = new PaymentResponse
            {
                PaymentStatus = paymentResult.Status.ToString(),
                PaymentMethod = paymentMethod.ToString(),
                TransactionId = paymentResult.TransactionId,
                Message = paymentResult.Message
            }
        };
    }

    public async Task<IReadOnlyList<OrderResponse>> GetUserOrdersAsync(int userId)
    {
        var orders = await orderRepository.GetByUserIdAsync(userId);
        return orders.Select(MapToResponse).ToList();
    }

    public async Task<OrderResponse?> GetOrderByIdAsync(int userId, int orderId)
    {
        var order = await orderRepository.GetByIdAsync(userId, orderId);
        return order is null ? null : MapToResponse(order);
    }

    private static PaymentMethod ParsePaymentMethod(string? paymentMethod)
    {
        var normalized = paymentMethod?
            .Replace(" ", string.Empty, StringComparison.Ordinal)
            .Replace("-", string.Empty, StringComparison.Ordinal)
            .Replace("_", string.Empty, StringComparison.Ordinal);

        if (string.Equals(normalized, "CashOnDelivery", StringComparison.OrdinalIgnoreCase))
        {
            return PaymentMethod.CashOnDelivery;
        }

        if (string.Equals(normalized, "UPISimulation", StringComparison.OrdinalIgnoreCase))
        {
            return PaymentMethod.UpiSimulation;
        }

        if (string.Equals(normalized, "CardSimulation", StringComparison.OrdinalIgnoreCase))
        {
            return PaymentMethod.CardSimulation;
        }

        throw new ArgumentException(
            "Payment method must be CashOnDelivery, UpiSimulation, or CardSimulation.",
            nameof(paymentMethod));
    }

    private static void ValidateShippingAddress(string? shippingAddress)
    {
        if (string.IsNullOrWhiteSpace(shippingAddress))
        {
            throw new ArgumentException("Shipping address is required.", nameof(shippingAddress));
        }

        if (shippingAddress.Trim().Length > 500)
        {
            throw new ArgumentException(
                "Shipping address cannot exceed 500 characters.",
                nameof(shippingAddress));
        }
    }

    private static string CreateOrderNumber(DateTime orderDate)
    {
        var suffix = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        return $"ORD-{orderDate:yyyyMMddHHmmssfff}-{suffix}";
    }

    private static OrderResponse MapToResponse(Order order)
    {
        return new OrderResponse
        {
            OrderId = order.OrderId,
            OrderNumber = order.OrderNumber,
            OrderDate = order.OrderDate,
            TotalAmount = order.TotalAmount,
            OrderStatus = order.OrderStatus.ToString(),
            PaymentStatus = order.PaymentStatus.ToString(),
            PaymentMethod = order.PaymentMethod.ToString(),
            ShippingAddress = order.ShippingAddress,
            OrderItems = order.OrderItems.Select(orderItem => new OrderItemResponse
            {
                OrderItemId = orderItem.OrderItemId,
                ProductId = orderItem.ProductId,
                ProductName = orderItem.ProductName,
                UnitPrice = orderItem.UnitPrice,
                Quantity = orderItem.Quantity,
                Subtotal = orderItem.Subtotal
            }).ToList()
        };
    }
}
