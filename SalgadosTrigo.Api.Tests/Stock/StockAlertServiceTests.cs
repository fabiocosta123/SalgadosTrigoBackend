using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Catalog;
using SalgadosTrigo.Api.Entities.Stock;
using SalgadosTrigo.Api.Services.Catalog;
using SalgadosTrigo.Api.Services.Stock;

namespace SalgadosTrigo.Api.Tests.Stock;

public class StockAlertServiceTests
{
    [Fact]
    public async Task Balance_below_minimum_appears_and_null_minimum_does_not()
    {
        var (products, alerts, db) = await CreateServices();
        await products.SetMinimum(1, 20m);
        await products.SetMinimum(2, null);

        var rows = await alerts.List();

        var row = Assert.Single(rows);
        Assert.Equal(1L, row.ProductId);
        Assert.Equal(7.5m, row.Quantity);
        Assert.Equal(20m, row.MinimumQuantity);
        Assert.Equal(7.5m, (await db.StockBalances.SingleAsync(balance => balance.ProductId == 1)).Quantity);
    }

    [Fact]
    public async Task Product_without_balance_and_with_minimum_appears_as_zero()
    {
        var (products, alerts, _) = await CreateServices();
        await products.SetMinimum(3, 5m);

        var rows = await alerts.List();

        var row = Assert.Single(rows, item => item.ProductId == 3);
        Assert.Equal(0m, row.Quantity);
        Assert.Equal(5m, row.MinimumQuantity);
    }

    private static async Task<(ProductService Products, StockAlertService Alerts, AppDbContext Db)> CreateServices()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        db.Products.AddRange(
            new Product { Id = 1, Name = "Farinha", Kind = "materia_prima", Unit = "kg" },
            new Product { Id = 2, Name = "Queijo", Kind = "materia_prima", Unit = "kg" },
            new Product { Id = 3, Name = "Coxinha", Kind = "produto_acabado", Unit = "un" });
        db.StockBalances.AddRange(
            new StockBalance { ProductId = 1, Quantity = 7.5m },
            new StockBalance { ProductId = 2, Quantity = 1m });
        await db.SaveChangesAsync();
        return (new ProductService(db), new StockAlertService(db), db);
    }
}
