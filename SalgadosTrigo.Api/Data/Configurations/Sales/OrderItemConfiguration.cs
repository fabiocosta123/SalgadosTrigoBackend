using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SalgadosTrigo.Api.Entities.Catalog;
using SalgadosTrigo.Api.Entities.Sales;

namespace SalgadosTrigo.Api.Data.Configurations.Sales
{
    public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
    {
        public void Configure(EntityTypeBuilder<OrderItem> builder)
        {
            builder.ToTable("order_items");

            builder.Property(item => item.Quantity).HasPrecision(14, 3);
            builder.Property(item => item.UnitPrice).HasPrecision(14, 2);
            builder.Property(item => item.UnitCost).HasPrecision(14, 2);
            builder.Property(item => item.LineTotal).HasPrecision(14, 2);

            builder.HasIndex(item => new { item.OrderId, item.ProductId }).IsUnique();
            builder.HasIndex(item => item.ProductId);

            builder.HasOne<Order>()
                .WithMany()
                .HasForeignKey(item => item.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne<Product>()
                .WithMany()
                .HasForeignKey(item => item.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}