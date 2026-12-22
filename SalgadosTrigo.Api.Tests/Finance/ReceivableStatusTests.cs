using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Finance;
using SalgadosTrigo.Api.Services.Finance;

namespace SalgadosTrigo.Api.Tests.Finance;

public class ReceivableStatusTests
{
    [Fact]
    public void Overdue_is_read_without_changing_due_date_or_days()
    {
        var receivable = new Receivable
        {
            Status = "aberto",
            DueDate = new DateOnly(2026, 12, 1),
            DaysApplied = 7,
            Amount = 200m
        };

        var shown = ReceivableService.DisplayStatus(receivable, new DateOnly(2026, 12, 22));

        Assert.Equal("vencido", shown);
        Assert.Equal("aberto", receivable.Status);
        Assert.Equal(new DateOnly(2026, 12, 1), receivable.DueDate);
        Assert.Equal(7, receivable.DaysApplied);
    }

    [Fact]
    public void No_new_table_is_created_for_receivable_status()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=salgadostrigo_model;Username=model;Password=model")
            .Options;
        using var context = new AppDbContext(options);
        var model = context.GetService<IDesignTimeModel>().Model;
        var tables = model.GetEntityTypes().Select(entity => entity.GetTableName()).ToArray();

        Assert.Contains("receivables", tables);
        Assert.DoesNotContain("receivable_statuses", tables);
        Assert.True(model.FindEntityType(typeof(Receivable))!.FindProperty(nameof(Receivable.PaidAt))!.IsNullable);
        Assert.True(model.FindEntityType(typeof(Receivable))!.FindProperty(nameof(Receivable.PaidAmount))!.IsNullable);
    }
}
