using E_Commerce_Application_Revision.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace E_Commerce_Application_Revision.Configurations;

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("Orders");

        builder.HasKey(order => order.OrderId);

        builder.Property(order => order.UserId)
            .IsRequired();

        builder.Property(order => order.OrderNumber)
            .IsRequired()
            .HasMaxLength(40);

        builder.HasIndex(order => order.OrderNumber)
            .IsUnique();

        builder.Property(order => order.OrderDate)
            .IsRequired()
            .HasDefaultValueSql("GETDATE()");

        builder.Property(order => order.TotalAmount)
            .IsRequired()
            .HasPrecision(18, 2);

        builder.Property(order => order.OrderStatus)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired()
            .HasDefaultValue(OrderStatus.Pending);

        builder.Property(order => order.PaymentStatus)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired()
            .HasDefaultValue(PaymentStatus.Pending);

        builder.Property(order => order.PaymentMethod)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(order => order.ShippingAddress)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(order => order.CreatedAt)
            .IsRequired()
            .HasDefaultValueSql("GETDATE()");

        builder.Property(order => order.UpdatedAt)
            .IsRequired()
            .HasDefaultValueSql("GETDATE()");

        builder.HasOne(order => order.User)
            .WithMany()
            .HasForeignKey(order => order.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(order => order.OrderItems)
            .WithOne(orderItem => orderItem.Order)
            .HasForeignKey(orderItem => orderItem.OrderId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
