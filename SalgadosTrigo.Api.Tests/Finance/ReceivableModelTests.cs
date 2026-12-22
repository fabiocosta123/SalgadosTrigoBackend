using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Finance;

namespace SalgadosTrigo.Api.Tests.Finance;

public class ReceivableModelTests
{
    private readonly IEntityType _rule;
    private readonly IEntityType _receivable;

    public ReceivableModelTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=salgadostrigo_model;Username=model;Password=model")
            .Options;

        using var context = new AppDbContext(options);
        var model = context.GetService<IDesignTimeModel>().Model;
        _rule = model.FindEntityType(typeof(PaymentTermRule))!;
        _receivable = model.FindEntityType(typeof(Receivable))!;
    }

    [Fact]
    public void Payment_term_rules_seed_the_four_bands()
    {
        Assert.Equal("payment_term_rules", _rule.GetTableName());
        Assert.True(_rule.FindProperty(nameof(PaymentTermRule.MaxAmount))!.IsNullable);

        var bands = _rule.GetSeedData()
            .OrderBy(row => (long)row[nameof(PaymentTermRule.Id)]!)
            .Select(row => (
                (decimal)row[nameof(PaymentTermRule.MinAmount)]!,
                (decimal?)row[nameof(PaymentTermRule.MaxAmount)],
                (int)row[nameof(PaymentTermRule.Days)]!))
            .ToArray();

        Assert.Equal(
            new (decimal, decimal?, int)[]
            {
                (0m, 200.00m, 7),
                (200.01m, 399.99m, 14),
                (400.00m, 600.00m, 21),
                (600.01m, null, 28)
            },
            bands);
    }

    [Fact]
    public void Receivables_keep_the_due_date_and_one_row_per_order()
    {
        Assert.Equal("receivables", _receivable.GetTableName());
        Assert.Equal(20, _receivable.FindProperty(nameof(Receivable.Status))!.GetMaxLength());
        Assert.Equal("date", _receivable.FindProperty(nameof(Receivable.DueDate))!.GetColumnType());
        Assert.True(_receivable.FindProperty(nameof(Receivable.RuleId))!.IsNullable);
        Assert.True(_receivable.FindProperty(nameof(Receivable.PaidAt))!.IsNullable);
        Assert.True(_receivable.FindProperty(nameof(Receivable.PaidAmount))!.IsNullable);
        Assert.Equal("now()", _receivable.FindProperty(nameof(Receivable.CreatedAt))!.GetDefaultValueSql());

        var amount = _receivable.FindProperty(nameof(Receivable.Amount))!;
        Assert.Equal(14, amount.GetPrecision());
        Assert.Equal(2, amount.GetScale());

        var unique = Assert.Single(_receivable.GetIndexes(), index => index.IsUnique);
        Assert.Equal(nameof(Receivable.OrderId), unique.Properties.Single().Name);

        Assert.All(_receivable.GetForeignKeys(), key => Assert.Equal(DeleteBehavior.Restrict, key.DeleteBehavior));
        Assert.Equal(3, _receivable.GetForeignKeys().Count());
    }
}