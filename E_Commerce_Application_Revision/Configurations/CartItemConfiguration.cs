using E_Commerce_Application_Revision.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace E_Commerce_Application_Revision.Configurations;

public class CartItemConfiguration : IEntityTypeConfiguration<CartItem>
{
    public void Configure(EntityTypeBuilder<CartItem> builder)
    {
        builder.ToTable("CartItems");

        builder.HasKey(cartItem => cartItem.CartItemId);

        builder.Property(cartItem => cartItem.CartId)
            .IsRequired();

        builder.Property(cartItem => cartItem.ProductId)
            .IsRequired();

        builder.Property(cartItem => cartItem.Quantity)
            .IsRequired();

        builder.Property(cartItem => cartItem.UnitPrice)
            .IsRequired()
            .HasPrecision(18, 2);

        builder.Property(cartItem => cartItem.AddedAt)
            .IsRequired()
            .HasDefaultValueSql("GETDATE()");

        builder.HasIndex(cartItem => new { cartItem.CartId, cartItem.ProductId })
            .IsUnique();

        builder.HasOne(cartItem => cartItem.Product)
            .WithMany()
            .HasForeignKey(cartItem => cartItem.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
