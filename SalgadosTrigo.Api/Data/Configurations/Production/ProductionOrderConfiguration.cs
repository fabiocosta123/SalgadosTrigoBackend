using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SalgadosTrigo.Api.Entities.Catalog;
using SalgadosTrigo.Api.Entities.Identity;
using SalgadosTrigo.Api.Entities.Production;

namespace SalgadosTrigo.Api.Data.Configurations.Production
{
    public class ProductionOrderConfiguration : IEntityTypeConfiguration<ProductionOrder>
    {
        public void Configure(EntityTypeBuilder<ProductionOrder> builder)
        {
            builder.ToTable("production_orders");

            builder.Property(order => order.QuantityProduced).HasPrecision(14, 3);
            builder.Property(order => order.ExpectedLossPercent).HasPrecision(5, 2);
            builder.Property(order => order.ActualLossQuantity).HasPrecision(14, 3);

            builder.Property(order => order.CreatedAt).HasDefaultValueSql("now()");

            builder.HasOne<Product>()
                .WithMany()
                .HasForeignKey(order => order.FinishedProductId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<User>()
                .WithMany()
                .HasForeignKey(order => order.CreatedById)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}