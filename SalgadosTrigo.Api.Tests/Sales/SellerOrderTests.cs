using System.Reflection;
using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Contracts.Sales;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Catalog;
using SalgadosTrigo.Api.Entities.Identity;
using SalgadosTrigo.Api.Entities.Sales;
using SalgadosTrigo.Api.Entities.Stock;
using SalgadosTrigo.Api.Services.Finance;
using SalgadosTrigo.Api.Services.Sales;
using SalgadosTrigo.Api.Services.Stock;

namespace SalgadosTrigo.Api.Tests.Sales;

public class SellerOrderTests
{
    [Fact]
    public async Task Seller_sees_only_own_orders_of_the_day_without_cost()
    {
        var date = DateOnly.FromDateTime(DateTime.UtcNow);
        var (service, db) = await CreateService();
        var mine = await service.Register(Request("rascunho"), sellerId: 4);
        await service.Register(Request("confirmado"), sellerId: 5);

        var rows = await service.ListMine(4, date);

        var row = Assert.Single(rows);
        Assert.Equal(mine.Order!.Id, row.Id);
        Assert.Equal("rascunho", row.Status);
        Assert.Equal(8.50m, Assert.Single(row.Items).UnitPrice);
        Assert.Null(typeof(OrderItemResponse).GetProperty("UnitCost"));
        Assert.Equal(1.25m, (await db.OrderItems.SingleAsync(item => item.OrderId == mine.Order.Id)).UnitCost);
    }

    private static OrderRequest Request(string status)
    {
        return new OrderRequest
        {
            CustomerId = 1,
            PaymentMethod = "dinheiro",
            Status = status,
            Items = [new OrderItemRequest { ProductId = 2, Quantity = 1m }]
        };
    }

    private static async Task<(OrderService Service, AppDbContext Db)> CreateService()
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
        db.Products.Add(new Product { Id = 2, Name = "Coxinha", Kind = "produto_acabado", Unit = "un", CurrentSalePrice = 8.50m });
        db.StockMovements.Add(new StockMovement
        {
            ProductId = 2,
            Direction = "entrada",
            Quantity = 12m,
            Reason = "producao_entrada",
            UnitCost = 1.25m,
            BalanceAfter = 12m,
            CreatedById = 4,
            CreatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();
        return (new OrderService(db, new ReceivableService(db), new StockPostingService(db)), db);
    }
}
