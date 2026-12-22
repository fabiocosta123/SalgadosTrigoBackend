using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Authorization;
using SalgadosTrigo.Api.Controllers.Reports;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Catalog;
using SalgadosTrigo.Api.Entities.Identity;
using SalgadosTrigo.Api.Entities.Sales;
using SalgadosTrigo.Api.Services.Reports;

namespace SalgadosTrigo.Api.Tests.Reports;

public class SalesReportServiceTests
{
    [Fact]
    public async Task Top_customers_orders_by_confirmed_order_count()
    {
        var (service, _) = await CreateService();

        var rows = await service.TopCustomers();

        Assert.Equal(2, rows.Count);
        Assert.Equal(1L, rows[0].CustomerId);
        Assert.Equal("Mercado Silva", rows[0].Name);
        Assert.Equal("atacado", rows[0].Segment);
        Assert.Equal("Goiânia", rows[0].City);
        Assert.Equal(2, rows[0].OrderCount);
        Assert.Equal(2L, rows[1].CustomerId);
        Assert.Equal(1, rows[1].OrderCount);
    }

    [Fact]
    public async Task Top_products_orders_by_confirmed_quantity()
    {
        var (service, _) = await CreateService();

        var rows = await service.TopProducts();

        Assert.Equal(2, rows.Count);
        Assert.Equal(2L, rows[0].ProductId);
        Assert.Equal("Coxinha", rows[0].Name);
        Assert.Equal("salgado", rows[0].Category);
        Assert.Equal(10m, rows[0].Quantity);
        Assert.Equal(3L, rows[1].ProductId);
        Assert.Equal(3m, rows[1].Quantity);
    }

    [Fact]
    public void Reports_use_the_finance_policy()
    {
        var authorize = typeof(SalesReportsController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .Cast<AuthorizeAttribute>()
            .Single();

        Assert.Equal(RolePolicies.Finance, authorize.Policy);
    }

    private static async Task<(SalesReportService Service, AppDbContext Db)> CreateService()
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
        db.Customers.AddRange(
            new Customer { Id = 1, Name = "Mercado Silva", Segment = "atacado", City = "Goiânia", CreatedById = 4, IsActive = true },
            new Customer { Id = 2, Name = "Bar Central", Segment = "varejo", City = "Anápolis", CreatedById = 4, IsActive = true });
        db.Products.AddRange(
            new Product { Id = 2, Name = "Coxinha", Kind = "produto_acabado", Unit = "un", Category = "salgado", CurrentSalePrice = 8.50m },
            new Product { Id = 3, Name = "Pastel", Kind = "produto_acabado", Unit = "un", Category = "salgado", CurrentSalePrice = 7m });

        var now = new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);
        db.Orders.AddRange(
            Order(1, 1, "confirmado", now),
            Order(2, 1, "confirmado", now),
            Order(3, 2, "confirmado", now),
            Order(4, 1, "rascunho", now),
            Order(5, 2, "cancelado", now));
        db.OrderItems.AddRange(
            Item(1, 1, 2, 4m),
            Item(2, 2, 2, 6m),
            Item(3, 3, 3, 3m),
            Item(4, 4, 2, 100m),
            Item(5, 5, 3, 50m));
        await db.SaveChangesAsync();
        return (new SalesReportService(db), db);
    }

    private static Order Order(long id, long customerId, string status, DateTimeOffset now)
    {
        return new Order
        {
            Id = id,
            CustomerId = customerId,
            SellerId = 4,
            Segment = customerId == 1 ? "atacado" : "varejo",
            PaymentMethod = "dinheiro",
            Status = status,
            OrderedAt = now,
            Subtotal = 10m,
            DiscountAmount = 0m,
            TotalAmount = 10m,
            CancelledAt = status == "cancelado" ? now : null,
            CreatedAt = now
        };
    }

    private static OrderItem Item(long id, long orderId, long productId, decimal quantity)
    {
        return new OrderItem
        {
            Id = id,
            OrderId = orderId,
            ProductId = productId,
            Quantity = quantity,
            UnitPrice = 1m,
            LineTotal = quantity
        };
    }
}