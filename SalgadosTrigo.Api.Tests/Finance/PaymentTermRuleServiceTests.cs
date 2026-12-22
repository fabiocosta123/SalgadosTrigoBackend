using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Authorization;
using SalgadosTrigo.Api.Contracts.Finance;
using SalgadosTrigo.Api.Contracts.Sales;
using SalgadosTrigo.Api.Controllers.Finance;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Catalog;
using SalgadosTrigo.Api.Entities.Finance;
using SalgadosTrigo.Api.Entities.Identity;
using SalgadosTrigo.Api.Services.Finance;
using SalgadosTrigo.Api.Services.Sales;

namespace SalgadosTrigo.Api.Tests.Finance;

public class PaymentTermRuleServiceTests
{
    [Fact]
    public async Task Changing_a_band_affects_only_the_next_boleto()
    {
        var (orders, rules, db) = await CreateServices();

        var first = await orders.Register(Boleto(), sellerId: 4);
        Assert.NotNull(first.Order);
        var saved = await db.Receivables.SingleAsync();
        var savedDueDate = saved.DueDate;
        var savedDays = saved.DaysApplied;

        var updated = await rules.Update(1, new PaymentTermRuleRequest
        {
            MinAmount = 0m,
            MaxAmount = 200.00m,
            Days = 10,
            IsActive = true,
            SortOrder = 1
        });

        Assert.NotNull(updated.Rule);
        Assert.Equal(10, updated.Rule.Days);

        var unchanged = await db.Receivables.SingleAsync(item => item.Id == saved.Id);
        Assert.Equal(savedDays, unchanged.DaysApplied);
        Assert.Equal(savedDueDate, unchanged.DueDate);
        Assert.Equal(7, unchanged.DaysApplied);

        var second = await orders.Register(Boleto(), sellerId: 4);
        Assert.NotNull(second.Order);
        var next = await db.Receivables.SingleAsync(item => item.OrderId == second.Order.Id);
        Assert.Equal(10, next.DaysApplied);
        Assert.Equal(DateOnly.FromDateTime(second.Order.OrderedAt.UtcDateTime).AddDays(10), next.DueDate);
    }

    [Fact]
    public void Only_the_administrator_policy_protects_the_bands()
    {
        var authorize = typeof(PaymentTermRulesController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .Cast<AuthorizeAttribute>()
            .Single();

        Assert.Equal(RolePolicies.PaymentTerms, authorize.Policy);
    }

    private static OrderRequest Boleto()
    {
        return new OrderRequest
        {
            CustomerId = 1,
            PaymentMethod = "boleto",
            Status = "confirmado",
            Items = [new OrderItemRequest { ProductId = 2, Quantity = 1m }]
        };
    }

    private static async Task<(OrderService Orders, PaymentTermRuleService Rules, AppDbContext Db)> CreateServices()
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
            CurrentSalePrice = 200m
        });
        db.PaymentTermRules.AddRange(
            new PaymentTermRule { Id = 1, MinAmount = 0m, MaxAmount = 200.00m, Days = 7, IsActive = true, SortOrder = 1 },
            new PaymentTermRule { Id = 2, MinAmount = 200.01m, MaxAmount = 399.99m, Days = 14, IsActive = true, SortOrder = 2 },
            new PaymentTermRule { Id = 3, MinAmount = 400.00m, MaxAmount = 600.00m, Days = 21, IsActive = true, SortOrder = 3 },
            new PaymentTermRule { Id = 4, MinAmount = 600.01m, MaxAmount = null, Days = 28, IsActive = true, SortOrder = 4 });
        await db.SaveChangesAsync();

        var receivables = new ReceivableService(db);
        return (new OrderService(db, receivables, new SalgadosTrigo.Api.Services.Stock.StockPostingService(db)), new PaymentTermRuleService(db), db);
    }
}