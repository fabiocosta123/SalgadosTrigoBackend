using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Contracts.Sales;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Catalog;
using SalgadosTrigo.Api.Entities.Identity;
using SalgadosTrigo.Api.Entities.Stock;
using SalgadosTrigo.Api.Services.Finance;
using SalgadosTrigo.Api.Services.Reports;
using SalgadosTrigo.Api.Services.Sales;
using SalgadosTrigo.Api.Services.Stock;

namespace SalgadosTrigo.Api.Tests.Sales;

public class OrderCancelTests
{
    [Fact]
    public async Task Cancel_returns_the_same_quantity_that_left()
    {
        var (service, db) = await CreateService(45m);
        var confirmed = await service.Register(Request(120m), sellerId: 4);

        var cancelled = await service.Cancel(confirmed.Order!.Id, userId: 4, roleCode: "vendedor");

        Assert.Equal("cancelado", cancelled.Order!.Status);
        Assert.NotNull(cancelled.Order.CancelledAt);
        var entry = Assert.Single(await db.StockMovements
            .Where(movement => movement.ReferenceType == "order" && movement.Direction == "entrada")
            .ToListAsync());
        Assert.Equal("venda", entry.Reason);
        Assert.Equal(45m, entry.Quantity);
        Assert.Equal(45m, (await db.StockBalances.SingleAsync(balance => balance.ProductId == 2)).Quantity);
    }

    [Fact]
    public async Task Cancelled_order_stays_out_of_reports_and_production()
    {
        var (service, db) = await CreateService(45m);
        var confirmed = await service.Register(Request(120m), sellerId: 4);
        await service.Cancel(confirmed.Order!.Id, userId: 4, roleCode: "vendedor");

        var reports = new SalesReportService(db);
        Assert.Empty(await reports.TopCustomers());
        Assert.Empty(await reports.TopProducts());
        Assert.Equal(0m, await service.QuantityToProduce(confirmed.Order.Id, 2));
        Assert.Empty(await service.ListConfirmed());
    }

    private static OrderRequest Request(decimal quantity)
    {
        return new OrderRequest
        {
            CustomerId = 1,
            PaymentMethod = "dinheiro",
            Status = "confirmado",
            ScheduledProductionDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Items = [new OrderItemRequest { ProductId = 2, Quantity = quantity }]
        };
    }

    private static async Task<(OrderService Service, AppDbContext Db)> CreateService(decimal balance)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        db.Roles.Add(new Role { Id = 4, Code = "vendedor", Name = "Vendedor" });
        db.Users.Add(new User { Id = 4, Name = "Ana", Email = "ana@salgados.com", PasswordHash = "hash", RoleId = 4, IsActive = true });
        db.Customers.Add(new Customer { Id = 1, Name = "Mercado Silva", Segment = "atacado", CreatedById = 4, IsActive = true });
        db.Products.Add(new Product { Id = 2, Name = "Coxinha", Kind = "produto_acabado", Unit = "un", CurrentSalePrice = 8.50m });
        db.StockBalances.Add(new StockBalance { ProductId = 2, Quantity = balance });
        await db.SaveChangesAsync();
        return (new OrderService(db, new ReceivableService(db), new StockPostingService(db)), db);
    }
}
