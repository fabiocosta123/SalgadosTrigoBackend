using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Contracts.Stock;
using SalgadosTrigo.Api.Controllers.Stock;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Catalog;
using SalgadosTrigo.Api.Entities.Stock;
using SalgadosTrigo.Api.Services.Stock;

namespace SalgadosTrigo.Api.Tests.Stock;

public class FinishedStockServiceTests
{
    [Fact]
    public async Task List_returns_only_active_finished_products()
    {
        var (service, db) = await CreateService();

        var stock = await service.List();

        Assert.Equal(new long[] { 3, 2 }, stock.Select(item => item.ProductId).ToArray());

        var coxinha = stock[0];
        Assert.Equal("Coxinha", coxinha.Name);
        Assert.Equal("un", coxinha.Unit);
        Assert.Equal("coxinha", coxinha.Category);
        Assert.Equal(8.50m, coxinha.CurrentSalePrice);
        Assert.Equal(12m, coxinha.Quantity);

        Assert.Equal(0m, stock[1].Quantity);
        Assert.Equal(7m, stock[1].CurrentSalePrice);
        Assert.Equal(3, await db.StockBalances.CountAsync());
    }

    [Fact]
    public async Task Changed_balance_appears_on_the_next_query()
    {
        var (service, db) = await CreateService();

        var balance = await db.StockBalances.SingleAsync(item => item.ProductId == 3);
        balance.Quantity = 7m;
        await db.SaveChangesAsync();

        var stock = await service.List();

        Assert.Equal(7m, stock.Single(item => item.ProductId == 3).Quantity);
        Assert.Equal(0, await db.StockMovements.CountAsync());
    }

    [Fact]
    public void Response_has_no_unit_cost()
    {
        Assert.Null(typeof(FinishedStockResponse).GetProperty("UnitCost"));
        Assert.Null(typeof(FinishedStockResponse).GetProperty("SupplierId"));
    }

    [Fact]
    public void Seller_is_allowed()
    {
        var authorize = typeof(FinishedStockController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .Cast<AuthorizeAttribute>()
            .Single();

        Assert.Null(authorize.Policy);
    }

    private static async Task<(FinishedStockService Service, AppDbContext Db)> CreateService()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        db.Products.AddRange(
            new Product { Id = 1, Name = "Farinha", Kind = "materia_prima", Unit = "kg" },
            new Product { Id = 2, Name = "Pastel", Kind = "produto_acabado", Unit = "un", Category = "pastel", CurrentSalePrice = 7m },
            new Product { Id = 3, Name = "Coxinha", Kind = "produto_acabado", Unit = "un", Category = "coxinha", CurrentSalePrice = 8.50m },
            new Product { Id = 4, Name = "Enroladinho", Kind = "produto_acabado", Unit = "un", IsActive = false });
        db.StockBalances.AddRange(
            new StockBalance { ProductId = 1, Quantity = 20m },
            new StockBalance { ProductId = 3, Quantity = 12m },
            new StockBalance { ProductId = 4, Quantity = 5m });
        await db.SaveChangesAsync();
        return (new FinishedStockService(db), db);
    }
}