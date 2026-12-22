using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Catalog;
using SalgadosTrigo.Api.Entities.Identity;
using SalgadosTrigo.Api.Entities.Sales;
using SalgadosTrigo.Api.Services.Reports;

namespace SalgadosTrigo.Api.Tests.Reports;

public class SalesSummaryTests
{
    [Fact]
    public async Task Summary_uses_confirmed_total_and_does_not_add_discount_again()
    {
        var service = await CreateService();
        var from = new DateOnly(2026, 12, 22);
        var to = new DateOnly(2026, 12, 22);

        var summary = await service.SalesSummary(from, to);
        var csv = await service.ExportSalesSummary(from, to);

        Assert.Equal(90m, summary.Revenue);
        Assert.Equal(1, summary.OrderCount);
        Assert.Equal(90m, summary.AverageTicket);
        Assert.Equal(90m, Assert.Single(summary.Days).Revenue);
        Assert.Contains("90", csv);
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
        var day = new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);
        db.Orders.AddRange(
            Order(1, "confirmado", day, 99m, 9m, 90m),
            Order(2, "rascunho", day, 100m, 0m, 100m),
            Order(3, "cancelado", day, 70m, 0m, 70m));
        await db.SaveChangesAsync();
        return new SalesReportService(db);
    }

    private static Order Order(long id, string status, DateTimeOffset orderedAt, decimal subtotal, decimal discount, decimal total)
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
            Subtotal = subtotal,
            DiscountAmount = discount,
            TotalAmount = total,
            CancelledAt = status == "cancelado" ? orderedAt : null,
            CreatedAt = orderedAt
        };
    }
}
