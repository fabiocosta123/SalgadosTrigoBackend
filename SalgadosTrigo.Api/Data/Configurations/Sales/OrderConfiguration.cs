using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SalgadosTrigo.Api.Entities.Catalog;
using SalgadosTrigo.Api.Entities.Identity;
using SalgadosTrigo.Api.Entities.Sales;

namespace SalgadosTrigo.Api.Data.Configurations.Sales
{
    public class OrderConfiguration : IEntityTypeConfiguration<Order>
    {
        public void Configure(EntityTypeBuilder<Order> builder)
        {
            builder.ToTable("orders");

            builder.Property(order => order.Subtotal).HasPrecision(14, 2);
            builder.Property(order => order.DiscountAmount).HasPrecision(14, 2).HasDefaultValue(0m);
            builder.Property(order => order.TotalAmount).HasPrecision(14, 2);

            builder.Property(order => order.CreatedAt).HasDefaultValueSql("now()");
            builder.Property(order => order.RequestedDeliveryDate).HasColumnType("date");
            builder.Property(order => order.ScheduledProductionDate).HasColumnType("date");

            builder.HasIndex(order => new { order.CustomerId, order.OrderedAt }).IsDescending(false, true);
            builder.HasIndex(order => new { order.SellerId, order.OrderedAt });
            builder.HasIndex(order => new { order.Status, order.OrderedAt });

            builder.HasOne<Customer>()
                .WithMany()
                .HasForeignKey(order => order.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<User>()
                .WithMany()
                .HasForeignKey(order => order.SellerId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}