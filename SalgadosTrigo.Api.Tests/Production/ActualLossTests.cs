using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Contracts.Production;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Catalog;
using SalgadosTrigo.Api.Entities.Identity;
using SalgadosTrigo.Api.Entities.Production;
using SalgadosTrigo.Api.Entities.Stock;
using SalgadosTrigo.Api.Services.Production;
using SalgadosTrigo.Api.Services.Stock;

namespace SalgadosTrigo.Api.Tests.Production;

public class ActualLossTests
{
    [Fact]
    public async Task Actual_loss_is_saved_and_expected_loss_stays()
    {
        var (service, db) = await CreateService();
        var registered = await service.Register(new ProductionOrderRequest { FinishedProductId = 3, Quantity = 20m }, createdById: 2);

        var saved = await service.RecordActualLoss(registered.Order!.Id, 1.5m);

        Assert.Equal(1.5m, saved.Order!.ActualLossQuantity);
        Assert.Equal(12.5m, saved.Order.ExpectedLossPercent);
        Assert.Equal(12.5m, (await db.ProductionOrders.SingleAsync()).ExpectedLossPercent);
    }

    [Fact]
    public async Task Negative_actual_loss_is_refused()
    {
        var (service, db) = await CreateService();
        var registered = await service.Register(new ProductionOrderRequest { FinishedProductId = 3, Quantity = 20m }, createdById: 2);

        var refused = await service.RecordActualLoss(registered.Order!.Id, -1m);

        Assert.Null(refused.Order);
        Assert.Equal("Informe a perda real.", refused.Error);
        Assert.Null((await db.ProductionOrders.SingleAsync()).ActualLossQuantity);
    }

    private static async Task<(ProductionOrderService Service, AppDbContext Db)> CreateService()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        db.Roles.Add(new Role { Id = 2, Code = "funcionario", Name = "Funcionário" });
        db.Users.Add(new User { Id = 2, Name = "Bia", Email = "bia@salgados.com", PasswordHash = "hash", RoleId = 2, IsActive = true });
        db.Products.AddRange(
            new Product { Id = 1, Name = "Farinha", Kind = "materia_prima", Unit = "kg" },
            new Product { Id = 3, Name = "Coxinha", Kind = "produto_acabado", Unit = "un", CurrentSalePrice = 8.50m });
        db.Recipes.Add(new Recipe { Id = 1, FinishedProductId = 3, YieldQuantity = 20m });
        db.RecipeItems.Add(new RecipeItem { Id = 1, RecipeId = 1, RawMaterialId = 1, Quantity = 3m });
        db.StockBalances.Add(new StockBalance { ProductId = 1, Quantity = 5m });
        db.StockMovements.Add(new StockMovement
        {
            ProductId = 1,
            Direction = "entrada",
            Quantity = 5m,
            Reason = "compra",
            UnitCost = 4.20m,
            BalanceAfter = 5m,
            CreatedById = 2,
            CreatedAt = DateTimeOffset.UtcNow
        });
        db.Parameters.Add(new Parameter { Key = "perda_producao_percent", Value = "12.5" });
        await db.SaveChangesAsync();
        return (new ProductionOrderService(db, new ProductionPostingService(db, new StockPostingService(db))), db);
    }
}
