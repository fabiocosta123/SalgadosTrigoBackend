using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Authorization;
using SalgadosTrigo.Api.Controllers.Production;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Catalog;
using SalgadosTrigo.Api.Entities.Production;
using SalgadosTrigo.Api.Entities.Stock;
using SalgadosTrigo.Api.Services.Production;

namespace SalgadosTrigo.Api.Tests.Production;

public class ProductionForecastServiceTests
{
    [Fact]
    public async Task Forecast_discounts_the_current_loss_and_writes_nothing()
    {
        var (service, db) = await CreateService();

        var result = await service.Find(3);

        Assert.NotNull(result.Forecast);
        Assert.Equal(90m, result.Forecast.Quantity);
        Assert.Equal(10m, result.Forecast.ExpectedLossPercent);
        Assert.Equal(0, await db.ProductionOrders.CountAsync());

        var parameter = await db.Parameters.SingleAsync(item => item.Key == "perda_producao_percent");
        parameter.Value = "20";
        await db.SaveChangesAsync();

        var changed = await service.Find(3);

        Assert.NotNull(changed.Forecast);
        Assert.Equal(80m, changed.Forecast.Quantity);
        Assert.Equal(20m, changed.Forecast.ExpectedLossPercent);
        Assert.Equal(0, await db.ProductionOrders.CountAsync());
        Assert.Equal(100m, (await db.StockBalances.SingleAsync()).Quantity);
    }

    [Fact]
    public async Task Raw_material_is_refused()
    {
        var (service, db) = await CreateService();

        var result = await service.Find(1);

        Assert.Null(result.Forecast);
        Assert.Equal("A previsão é só produto acabado.", result.Error);
        Assert.Equal(0, await db.ProductionOrders.CountAsync());
    }

    [Fact]
    public void Seller_is_refused_by_the_forecast_policy()
    {
        var authorize = typeof(ProductionForecastsController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .Cast<AuthorizeAttribute>()
            .Single();

        Assert.Equal(RolePolicies.Costs, authorize.Policy);
    }

    private static async Task<(ProductionForecastService Service, AppDbContext Db)> CreateService()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        db.Products.AddRange(
            new Product { Id = 1, Name = "Farinha", Kind = "materia_prima", Unit = "kg" },
            new Product { Id = 3, Name = "Coxinha", Kind = "produto_acabado", Unit = "un" });
        db.Recipes.Add(new Recipe
        {
            Id = 1,
            FinishedProductId = 3,
            YieldQuantity = 1m,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        db.RecipeItems.Add(new RecipeItem { RecipeId = 1, RawMaterialId = 1, Quantity = 1m });
        db.StockBalances.Add(new StockBalance
        {
            ProductId = 1,
            Quantity = 100m,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        db.Parameters.Add(new Parameter
        {
            Key = "perda_producao_percent",
            Value = "10",
            UpdatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();
        return (new ProductionForecastService(db), db);
    }
}