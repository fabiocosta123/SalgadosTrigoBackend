using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Contracts.Sales;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Catalog;
using SalgadosTrigo.Api.Entities.Finance;
using SalgadosTrigo.Api.Entities.Identity;
using SalgadosTrigo.Api.Services.Finance;
using SalgadosTrigo.Api.Services.Sales;
using System.Globalization;

namespace SalgadosTrigo.Api.Tests.Finance;

public class ReceivableServiceTests
{
    [Theory]
    [InlineData("200.00", 7, 1L)]
    [InlineData("200.01", 14, 2L)]
    [InlineData("399.99", 14, 2L)]
    [InlineData("400.00", 21, 3L)]
    [InlineData("600.00", 21, 3L)]
    [InlineData("600.01", 28, 4L)]
    public async Task Confirmed_boleto_opens_a_receivable_on_the_band(string amountText, int days, long ruleId)
    {
        var amount = decimal.Parse(amountText, CultureInfo.InvariantCulture);
        var (service, db) = await CreateService(amount);

        var result = await service.Register(Request("boleto", "confirmado"), sellerId: 4);

        Assert.NotNull(result.Order);
        var receivable = Assert.Single(await db.Receivables.ToListAsync());
        Assert.Equal(result.Order.Id, receivable.OrderId);
        Assert.Equal(1L, receivable.CustomerId);
        Assert.Equal(ruleId, receivable.RuleId);
        Assert.Equal(amount, receivable.Amount);
        Assert.Equal(days, receivable.DaysApplied);
        Assert.Equal("aberto", receivable.Status);
        Assert.Equal(DateOnly.FromDateTime(result.Order.OrderedAt.UtcDateTime).AddDays(days), receivable.DueDate);
    }

    [Fact]
    public async Task Pix_and_boleto_draft_do_not_open_a_receivable()
    {
        var (service, db) = await CreateService(200m);

        var pix = await service.Register(Request("pix", "confirmado"), sellerId: 4);
        var draft = await service.Register(Request("boleto", "rascunho"), sellerId: 4);

        Assert.NotNull(pix.Order);
        Assert.NotNull(draft.Order);
        Assert.Equal(0, await db.Receivables.CountAsync());
    }

    private static OrderRequest Request(string paymentMethod, string status)
    {
        return new OrderRequest
        {
            CustomerId = 1,
            PaymentMethod = paymentMethod,
            Status = status,
            Items = [new OrderItemRequest { ProductId = 2, Quantity = 1m }]
        };
    }

    private static async Task<(OrderService Service, AppDbContext Db)> CreateService(decimal price)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        db.Roles.Add(new Role { Id = 4, Code = "vendedor", Name = "Vendedor" });
        db.Users.Add(new User
        {
            Id = 4,
            Name = "Ana",
            Email = "ana@salgados.com",
            PasswordHash = "hash",
            RoleId = 4,
            IsActive = true
        });
        db.Customers.Add(new Customer
        {
            Id = 1,
            Name = "Mercado Silva",
            Segment = "atacado",
            CreatedById = 4,
            IsActive = true
        });
        db.Products.Add(new Product
        {
            Id = 2,
            Name = "Coxinha",
            Kind = "produto_acabado",
            Unit = "un",
            CurrentSalePrice = price
        });
        db.PaymentTermRules.AddRange(
            new PaymentTermRule { Id = 1, MinAmount = 0m, MaxAmount = 200.00m, Days = 7, IsActive = true, SortOrder = 1 },
            new PaymentTermRule { Id = 2, MinAmount = 200.01m, MaxAmount = 399.99m, Days = 14, IsActive = true, SortOrder = 2 },
            new PaymentTermRule { Id = 3, MinAmount = 400.00m, MaxAmount = 600.00m, Days = 21, IsActive = true, SortOrder = 3 },
            new PaymentTermRule { Id = 4, MinAmount = 600.01m, MaxAmount = null, Days = 28, IsActive = true, SortOrder = 4 });
        await db.SaveChangesAsync();
        return (new OrderService(db, new ReceivableService(db), new SalgadosTrigo.Api.Services.Stock.StockPostingService(db)), db);
    }
}