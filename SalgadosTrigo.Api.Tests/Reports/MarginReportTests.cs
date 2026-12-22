using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Catalog;
using SalgadosTrigo.Api.Entities.Identity;
using SalgadosTrigo.Api.Entities.Sales;
using SalgadosTrigo.Api.Services.Reports;

namespace SalgadosTrigo.Api.Tests.Reports;

public class MarginReportTests
{
    [Fact]
    public async Task Confirmed_item_enters_margin_and_draft_stays_out()
    {
        var service = await CreateService();

        var report = await service.Margin(new DateOnly(2026, 12, 22), new DateOnly(2026, 12, 22));

        Assert.Equal(1, report.ItemCount);
        Assert.Equal(22.00m, report.Margin);
        Assert.Equal(22.00m, report.AverageMargin);
    }

    private static async Task<SalesReportService> CreateService()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        db.Roles.Add(new Role { Id = 4, Code = "vendedor", Name = "Vendedor" });
        db.Users.Add(new User { Id = 4, Name = "Ana", Email = "ana@salgados.com", PasswordHash = "hash", RoleId = 4, IsActive = true });
        db.Customers.Add(new Customer { Id = 1, Name = "Mercado Silva", Segment = "atacado", CreatedById = 4, IsActive = true });
        db.Products.Add(new Product { Id = 2, Name = "Coxinha", Kind = "produto_acabado", Unit = "un", CurrentSalePrice = 3.20m });
        var day = new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);
        db.Orders.AddRange(
            Order(1, "confirmado", day),
            Order(2, "rascunho", day));
        db.OrderItems.AddRange(
            new OrderItem { Id = 1, OrderId = 1, ProductId = 2, Quantity = 10m, UnitPrice = 3.20m, UnitCost = 1.00m, LineTotal = 32m },
            new OrderItem { Id = 2, OrderId = 2, ProductId = 2, Quantity = 10m, UnitPrice = 3.20m, UnitCost = 1.00m, LineTotal = 32m });
        await db.SaveChangesAsync();
        return new SalesReportService(db);
    }

    private static Order Order(long id, string status, DateTimeOffset orderedAt)
    {
        return new Order
        {
            Id = id,
            CustomerId = 1,
            SellerId = 4,
            Segment = "atacado",
            PaymentMethod = "dinheiro",
            Status = status,
            OrderedAt = orderedAt,
            Subtotal = 32m,
            DiscountAmount = 0m,
            TotalAmount = 32m,
            CreatedAt = orderedAt
        };
    }
}
