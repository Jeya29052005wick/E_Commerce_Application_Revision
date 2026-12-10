namespace E_Commerce_Application_Revision.DTOs.Order;

public class OrderResponse
{
    public int OrderId { get; set; }

    public string OrderNumber { get; set; } = string.Empty;

    public DateTime OrderDate { get; set; }

    public decimal TotalAmount { get; set; }

    public string OrderStatus { get; set; } = string.Empty;

    public string PaymentStatus { get; set; } = string.Empty;

    public string PaymentMethod { get; set; } = string.Empty;

    public string ShippingAddress { get; set; } = string.Empty;

    public IReadOnlyList<OrderItemResponse> OrderItems { get; set; } = Array.Empty<OrderItemResponse>();
}
