using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SalgadosTrigo.Api.Entities.Identity;
using SalgadosTrigo.Api.Entities.Production;

namespace SalgadosTrigo.Api.Data.Configurations.Production
{
    public class ParameterConfiguration : IEntityTypeConfiguration<Parameter>
    {
        public void Configure(EntityTypeBuilder<Parameter> builder)
        {
            builder.ToTable("parameters");
            builder.HasKey(parameter => parameter.Key);

            builder.Property(parameter => parameter.UpdatedAt).HasDefaultValueSql("now()");

            builder.HasOne<User>()
                .WithMany()
                .HasForeignKey(parameter => parameter.UpdatedById)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasData(new Parameter
            {
                Key = "perda_producao_percent",
                Value = "10",
                UpdatedAt = new DateTimeOffset(2026, 11, 30, 0, 0, 0, TimeSpan.Zero)
            });


        }
    }
}