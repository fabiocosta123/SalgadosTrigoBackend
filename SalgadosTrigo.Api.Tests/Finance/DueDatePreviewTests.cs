using System.Globalization;
using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Contracts.Finance;
using SalgadosTrigo.Api.Controllers.Finance;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Finance;
using SalgadosTrigo.Api.Services.Finance;

namespace SalgadosTrigo.Api.Tests.Finance;

public class DueDatePreviewTests
{
    [Theory]
    [InlineData("200.00", 7, 1L)]
    [InlineData("200.01", 14, 2L)]
    [InlineData("399.99", 14, 2L)]
    [InlineData("400.00", 21, 3L)]
    [InlineData("600.00", 21, 3L)]
    [InlineData("600.01", 28, 4L)]
    public async Task Preview_returns_the_due_date_of_the_active_band(string amountText, int days, long ruleId)
    {
        var amount = decimal.Parse(amountText, CultureInfo.InvariantCulture);
        var service = await CreateService();

        var preview = await service.Preview(new DueDateRequest { Amount = amount });

        Assert.NotNull(preview);
        Assert.Equal(amount, preview.Amount);
        Assert.Equal(ruleId, preview.RuleId);
        Assert.Equal(days, preview.Days);
        Assert.Equal(DateOnly.FromDateTime(DateTime.UtcNow).AddDays(days), preview.DueDate);
    }

    [Fact]
    public async Task A_due_date_sent_by_the_phone_is_ignored()
    {
        var service = await CreateService();
        var sent = new DateOnly(2026, 1, 1);

        var preview = await service.Preview(new DueDateRequest
        {
            Amount = 200m,
            DueDate = sent
        });

        Assert.NotNull(preview);
        Assert.NotEqual(sent, preview.DueDate);
        Assert.Equal(DateOnly.FromDateTime(DateTime.UtcNow).AddDays(7), preview.DueDate);
    }

    [Fact]
    public void Seller_is_allowed()
    {
        var authorize = typeof(ReceivablesController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .Cast<AuthorizeAttribute>()
            .Single();

        Assert.Null(authorize.Policy);
    }

    private static async Task<ReceivableService> CreateService()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        db.PaymentTermRules.AddRange(
            new PaymentTermRule { Id = 1, MinAmount = 0m, MaxAmount = 200.00m, Days = 7, IsActive = true, SortOrder = 1 },
            new PaymentTermRule { Id = 2, MinAmount = 200.01m, MaxAmount = 399.99m, Days = 14, IsActive = true, SortOrder = 2 },
            new PaymentTermRule { Id = 3, MinAmount = 400.00m, MaxAmount = 600.00m, Days = 21, IsActive = true, SortOrder = 3 },
            new PaymentTermRule { Id = 4, MinAmount = 600.01m, MaxAmount = null, Days = 28, IsActive = true, SortOrder = 4 });
        await db.SaveChangesAsync();
        return new ReceivableService(db);
    }
}