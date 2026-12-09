namespace E_Commerce_Application_Revision.DTOs.Cart;

public class CartResponse
{
    public int CartId { get; set; }

    public int UserId { get; set; }

    public IReadOnlyList<CartItemResponse> Items { get; set; } = Array.Empty<CartItemResponse>();

    public decimal Total { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
