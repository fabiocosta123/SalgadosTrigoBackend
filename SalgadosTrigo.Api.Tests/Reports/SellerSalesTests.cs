using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Catalog;
using SalgadosTrigo.Api.Entities.Identity;
using SalgadosTrigo.Api.Entities.Sales;
using SalgadosTrigo.Api.Services.Reports;

namespace SalgadosTrigo.Api.Tests.Reports;

public class SellerSalesTests
{
    [Fact]
    public async Task Each_seller_sums_confirmed_orders_by_payment_method()
    {
        var service = await CreateService();

        var rows = await service.SellerSales(new DateOnly(2026, 12, 22), new DateOnly(2026, 12, 22));

        Assert.Equal(2, rows.Count);
        var ana = rows.Single(row => row.SellerId == 4 && row.PaymentMethod == "pix");
        Assert.Equal(90m, ana.TotalAmount);
        Assert.Equal(1, ana.OrderCount);
        var bruno = rows.Single(row => row.SellerId == 5 && row.PaymentMethod == "dinheiro");
        Assert.Equal(40m, bruno.TotalAmount);
    }

    private static async Task<SalesReportService> CreateService()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        db.Roles.Add(new Role { Id = 4, Code = "vendedor", Name = "Vendedor" });
        db.Users.AddRange(
            new User { Id = 4, Name = "Ana", Email = "ana@salgados.com", PasswordHash = "hash", RoleId = 4, IsActive = true },
            new User { Id = 5, Name = "Bruno", Email = "bruno@salgados.com", PasswordHash = "hash", RoleId = 4, IsActive = true });
        db.Customers.Add(new Customer { Id = 1, Name = "Mercado Silva", Segment = "atacado", CreatedById = 4, IsActive = true });
        var day = new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);
        db.Orders.AddRange(
            Order(1, 4, "pix", "confirmado", day, 90m),
            Order(2, 4, "pix", "rascunho", day, 100m),
            Order(3, 5, "dinheiro", "confirmado", day, 40m));
        await db.SaveChangesAsync();
        return new SalesReportService(db);
    }

    private static Order Order(long id, long sellerId, string payment, string status, DateTimeOffset orderedAt, decimal total)
    {
        return new Order
        {
            Id = id,
            CustomerId = 1,
            SellerId = sellerId,
            Segment = "atacado",
            PaymentMethod = payment,
            Status = status,
            OrderedAt = orderedAt,
            Subtotal = total,
            DiscountAmount = 0m,
            TotalAmount = total,
            CreatedAt = orderedAt
        };
    }
}
