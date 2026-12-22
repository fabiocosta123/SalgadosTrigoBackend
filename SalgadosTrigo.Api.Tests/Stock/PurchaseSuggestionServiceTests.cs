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

namespace SalgadosTrigo.Api.Tests.Stock;

public class PurchaseSuggestionServiceTests
{
    [Fact]
    public async Task Suggestion_covers_production_with_loss_and_the_minimum()
    {
        var date = new DateOnly(2026, 12, 22);
        var (orders, suggestions, db) = await CreateServices(date);
        await orders.Register(new OrderRequest
        {
            CustomerId = 1,
            PaymentMethod = "dinheiro",
            Status = "confirmado",
            ScheduledProductionDate = date,
            Items = [new OrderItemRequest { ProductId = 2, Quantity = 90m }]
        }, sellerId: 4);

        var rows = await suggestions.List(date);

        var row = Assert.Single(rows);
        Assert.Equal(1L, row.ProductId);
        Assert.Equal(10m, row.NeededForProduction);
        Assert.Equal(4m, row.StockQuantity);
        Assert.Equal(20m, row.MinimumQuantity);
        Assert.Equal(26m, row.SuggestedQuantity);
        Assert.Equal(0, await db.PurchaseEntries.CountAsync());
    }

    [Fact]
    public async Task Material_that_already_covers_production_and_minimum_stays_out()
    {
        var date = new DateOnly(2026, 12, 22);
        var (_, suggestions, db) = await CreateServices(date);
        var balance = await db.StockBalances.SingleAsync(item => item.ProductId == 1);
        balance.Quantity = 50m;
        await db.SaveChangesAsync();

        var rows = await suggestions.List(date);

        Assert.Empty(rows);
        Assert.Equal(0, await db.PurchaseEntries.CountAsync());
    }

    private static async Task<(OrderService Orders, PurchaseSuggestionService Suggestions, AppDbContext Db)> CreateServices(DateOnly date)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        db.Roles.Add(new Role { Id = 4, Code = "vendedor", Name = "Vendedor" });
        db.Users.Add(new User { Id = 4, Name = "Ana", Email = "ana@salgados.com", PasswordHash = "hash", RoleId = 4, IsActive = true });
        db.Customers.Add(new Customer { Id = 1, Name = "Mercado Silva", Segment = "atacado", CreatedById = 4, IsActive = true });
        db.Products.AddRange(
            new Product { Id = 1, Name = "Farinha", Kind = "materia_prima", Unit = "kg", MinimumQuantity = 20m },
            new Product { Id = 2, Name = "Coxinha", Kind = "produto_acabado", Unit = "un", CurrentSalePrice = 1m });
        db.StockBalances.AddRange(
            new StockBalance { ProductId = 1, Quantity = 4m },
            new StockBalance { ProductId = 2, Quantity = 0m });
        db.Recipes.Add(new Recipe { Id = 1, FinishedProductId = 2, YieldQuantity = 1m });
        db.RecipeItems.Add(new RecipeItem { Id = 1, RecipeId = 1, RawMaterialId = 1, Quantity = 0.1m });
        db.Parameters.Add(new Parameter { Key = "perda_producao_percent", Value = "10" });
        await db.SaveChangesAsync();
        var days = new ProductionDayService(db);
        return (new OrderService(db, new ReceivableService(db), new StockPostingService(db)), new PurchaseSuggestionService(db, days), db);
    }
}
