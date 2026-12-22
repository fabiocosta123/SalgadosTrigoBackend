using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SalgadosTrigo.Api.Entities.Catalog;
using SalgadosTrigo.Api.Entities.Finance;
using SalgadosTrigo.Api.Entities.Sales;

namespace SalgadosTrigo.Api.Data.Configurations.Finance
{
    public class ReceivableConfiguration : IEntityTypeConfiguration<Receivable>
    {
        public void Configure(EntityTypeBuilder<Receivable> builder)
        {
            builder.ToTable("receivables");

            builder.Property(receivable => receivable.Amount).HasPrecision(14, 2);
            builder.Property(receivable => receivable.PaidAmount).HasPrecision(14, 2);
            builder.Property(receivable => receivable.CreatedAt).HasDefaultValueSql("now()");

            builder.HasIndex(receivable => receivable.OrderId).IsUnique();
            builder.HasIndex(receivable => new { receivable.CustomerId, receivable.Status, receivable.DueDate });

            builder.HasOne<Order>()
                .WithMany()
                .HasForeignKey(receivable => receivable.OrderId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<Customer>()
                .WithMany()
                .HasForeignKey(receivable => receivable.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<PaymentTermRule>()
                .WithMany()
                .HasForeignKey(receivable => receivable.RuleId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}