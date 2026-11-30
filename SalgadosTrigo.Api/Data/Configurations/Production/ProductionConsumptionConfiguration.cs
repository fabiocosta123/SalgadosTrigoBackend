using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SalgadosTrigo.Api.Entities.Catalog;
using SalgadosTrigo.Api.Entities.Production;

namespace SalgadosTrigo.Api.Data.Configurations.Production
{
    public class ProductionConsumptionConfiguration : IEntityTypeConfiguration<ProductionConsumption>
    {
        public void Configure(EntityTypeBuilder<ProductionConsumption> builder)
        {
            builder.ToTable("production_consumptions");

            builder.Property(consumption => consumption.QuantityConsumed).HasPrecision(14, 3);
            builder.Property(consumption => consumption.UnitCost).HasPrecision(14, 2);

            builder.HasOne<ProductionOrder>()
                .WithMany()
                .HasForeignKey(consumption => consumption.ProductionOrderId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne<Product>()
                .WithMany()
                .HasForeignKey(consumption => consumption.RawMaterialId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}