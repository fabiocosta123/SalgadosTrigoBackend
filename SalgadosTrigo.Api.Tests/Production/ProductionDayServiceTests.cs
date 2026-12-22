using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Contracts.Sales;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Catalog;
using SalgadosTrigo.Api.Entities.Identity;
using SalgadosTrigo.Api.Entities.Production;
using SalgadosTrigo.Api.Entities.Stock;
using SalgadosTrigo.Api.Services.Finance;
using SalgadosTrigo.Api.Services.Production;
using SalgadosTrigo.Api.Services.Sales;
using SalgadosTrigo.Api.Services.Stock;

namespace SalgadosTrigo.Api.Tests.Production;

public class ProductionDayServiceTests
{
    [Fact]
    public async Task Day_sums_confirmed_orders_and_leaves_the_unshipped_quantity_to_produce()
    {
        var date = new DateOnly(2026, 12, 22);
        var (orders, days, db) = await CreateServices(date, 45m);
        await orders.Register(Request("confirmado", 80m, date), sellerId: 4);
        await orders.Register(Request("confirmado", 40m, date), sellerId: 4);
        await orders.Register(Request("rascunho", 10m, date), sellerId: 4);
        await orders.Register(Request("cancelado", 10m, date), sellerId: 4);

        var day = await days.Find(date);

        var row = Assert.Single(day.Products);
        Assert.Equal(120m, row.OrderedQuantity);
        Assert.Equal(45m, row.ReadyQuantity);
        Assert.Equal(75m, row.ToProduceQuantity);
        Assert.Equal(0, await db.ProductionOrders.CountAsync());
    }

    private static OrderRequest Request(string status, decimal quantity, DateOnly date)
    {
        return new OrderRequest
        {
            CustomerId = 1,
            PaymentMethod = "dinheiro",
            Status = status,
            ScheduledProductionDate = date,
            Items = [new OrderItemRequest { ProductId = 2, Quantity = quantity }]
        };
    }

    private static async Task<(OrderService Orders, ProductionDayService Days, AppDbContext Db)> CreateServices(DateOnly date, decimal finishedBalance)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        db.Roles.Add(new Role { Id = 4, Code = "vendedor", Name = "Vendedor" });
        db.Users.Add(new User { Id = 4, Name = "Ana", Email = "ana@salgados.com", PasswordHash = "hash", RoleId = 4, IsActive = true });
        db.Customers.Add(new Customer { Id = 1, Name = "Mercado Silva", Segment = "atacado", CreatedById = 4, IsActive = true });
        db.Products.AddRange(
            new Product { Id = 1, Name = "Farinha", Kind = "materia_prima", Unit = "kg" },
            new Product { Id = 2, Name = "Coxinha", Kind = "produto_acabado", Unit = "un", CurrentSalePrice = 1m });
        db.StockBalances.AddRange(
            new StockBalance { ProductId = 1, Quantity = 100m },
            new StockBalance { ProductId = 2, Quantity = finishedBalance });
        db.Recipes.Add(new Recipe { Id = 1, FinishedProductId = 2, YieldQuantity = 1m });
        db.RecipeItems.Add(new RecipeItem { Id = 1, RecipeId = 1, RawMaterialId = 1, Quantity = 0.1m });
        db.Parameters.Add(new Parameter { Key = "perda_producao_percent", Value = "10" });
        await db.SaveChangesAsync();
        return (new OrderService(db, new ReceivableService(db), new StockPostingService(db)), new ProductionDayService(db), db);
    }
}
