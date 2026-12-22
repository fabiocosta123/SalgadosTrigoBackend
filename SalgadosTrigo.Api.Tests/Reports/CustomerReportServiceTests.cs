using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Catalog;
using SalgadosTrigo.Api.Entities.Identity;
using SalgadosTrigo.Api.Entities.Sales;
using SalgadosTrigo.Api.Services.Reports;

namespace SalgadosTrigo.Api.Tests.Reports;

public class CustomerReportServiceTests
{
    [Fact]
    public async Task Top_spenders_sum_confirmed_total_after_discount()
    {
        var (service, _) = await CreateService();

        var rows = await service.TopSpenders();

        Assert.Equal(2, rows.Count);
        Assert.Equal(1L, rows[0].CustomerId);
        Assert.Equal(90m, rows[0].TotalAmount);
        Assert.Equal("atacado", rows[0].Segment);
        Assert.Equal(2L, rows[1].CustomerId);
        Assert.Equal(40m, rows[1].TotalAmount);
    }

    [Fact]
    public async Task Idle_customers_include_those_without_a_confirmed_order()
    {
        var (service, _) = await CreateService();

        var rows = await service.IdleCustomers(30);

        Assert.Contains(rows, row => row.CustomerId == 3 && row.LastOrderedAt == null);
        Assert.Contains(rows, row => row.CustomerId == 2 && row.LastOrderedAt != null);
        Assert.DoesNotContain(rows, row => row.CustomerId == 1);
        Assert.All(rows, row => Assert.True(row.IsActive || row.CustomerId == 3));
    }

    private static async Task<(SalesReportService Service, AppDbContext Db)> CreateService()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        db.Roles.Add(new Role { Id = 4, Code = "vendedor", Name = "Vendedor" });
        db.Users.Add(new User { Id = 4, Name = "Ana", Email = "ana@salgados.com", PasswordHash = "hash", RoleId = 4, IsActive = true });
        db.Customers.AddRange(
            new Customer { Id = 1, Name = "Mercado Silva", Segment = "atacado", City = "Goiânia", CreatedById = 4, IsActive = true },
            new Customer { Id = 2, Name = "Bar Central", Segment = "varejo", City = "Anápolis", CreatedById = 4, IsActive = true },
            new Customer { Id = 3, Name = "Padaria Nova", Segment = "varejo", City = "Goiânia", CreatedById = 4, IsActive = true });

        var recent = DateTimeOffset.UtcNow.AddDays(-2);
        var old = DateTimeOffset.UtcNow.AddDays(-40);
        db.Orders.AddRange(
            Order(1, 1, "confirmado", recent, 99m, 9m, 90m),
            Order(2, 2, "confirmado", old, 40m, 0m, 40m),
            Order(3, 2, "rascunho", recent, 1000m, 0m, 1000m),
            Order(4, 3, "cancelado", recent, 70m, 0m, 70m));
        await db.SaveChangesAsync();
        return (new SalesReportService(db), db);
    }

    private static Order Order(long id, long customerId, string status, DateTimeOffset orderedAt, decimal subtotal, decimal discount, decimal total)
    {
        return new Order
        {
            Id = id,
            CustomerId = customerId,
            SellerId = 4,
            Segment = customerId == 1 ? "atacado" : "varejo",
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
