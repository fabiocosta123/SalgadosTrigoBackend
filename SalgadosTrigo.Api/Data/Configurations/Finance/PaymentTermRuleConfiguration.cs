using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SalgadosTrigo.Api.Entities.Finance;

namespace SalgadosTrigo.Api.Data.Configurations.Finance
{
    public class PaymentTermRuleConfiguration : IEntityTypeConfiguration<PaymentTermRule>
    {
        public void Configure(EntityTypeBuilder<PaymentTermRule> builder)
        {
            builder.ToTable("payment_term_rules");

            builder.Property(rule => rule.MinAmount).HasPrecision(14, 2);
            builder.Property(rule => rule.MaxAmount).HasPrecision(14, 2);

            builder.HasData(
                new PaymentTermRule { Id = 1, MinAmount = 0m, MaxAmount = 200.00m, Days = 7, IsActive = true, SortOrder = 1 },
                new PaymentTermRule { Id = 2, MinAmount = 200.01m, MaxAmount = 399.99m, Days = 14, IsActive = true, SortOrder = 2 },
                new PaymentTermRule { Id = 3, MinAmount = 400.00m, MaxAmount = 600.00m, Days = 21, IsActive = true, SortOrder = 3 },
                new PaymentTermRule { Id = 4, MinAmount = 600.01m, MaxAmount = null, Days = 28, IsActive = true, SortOrder = 4 }
            );
        }
    }
}