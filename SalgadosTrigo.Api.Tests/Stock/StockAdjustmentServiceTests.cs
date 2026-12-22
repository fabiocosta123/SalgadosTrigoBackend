using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Contracts.Stock;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Catalog;
using SalgadosTrigo.Api.Entities.Identity;
using SalgadosTrigo.Api.Entities.Stock;
using SalgadosTrigo.Api.Services.Stock;

namespace SalgadosTrigo.Api.Tests.Stock;

public class StockAdjustmentServiceTests
{
    [Fact]
    public async Task Exit_adjustment_lowers_the_balance_with_reason_ajuste()
    {
        var (service, db) = await CreateService(10m, 4.00m);

        var result = await service.Register(new StockAdjustmentRequest
        {
            ProductId = 1,
            Direction = "saida",
            Quantity = 3m,
            Notes = "quebra"
        }, createdById: 2);

        Assert.NotNull(result.Adjustment);
        Assert.Equal(7m, result.Adjustment.BalanceAfter);
        var movement = await db.StockMovements.SingleAsync(row => row.Reason == "ajuste");
        Assert.Equal("saida", movement.Direction);
        Assert.Equal("quebra", movement.Notes);
    }

    [Fact]
    public async Task Negative_balance_is_refused_and_nothing_is_saved()
    {
        var (service, db) = await CreateService(2m, 4.00m);

        var result = await service.Register(new StockAdjustmentRequest
        {
            ProductId = 1,
            Direction = "saida",
            Quantity = 3m
        }, createdById: 2);

        Assert.Null(result.Adjustment);
        Assert.Equal("O saldo não pode ficar negativo.", result.Error);
        Assert.Equal(2m, (await db.StockBalances.SingleAsync()).Quantity);
        Assert.Equal(0, await db.StockMovements.CountAsync(row => row.Reason == "ajuste"));
    }

    [Fact]
    public async Task Entry_adjustment_with_cost_recalculates_the_average()
    {
        var (service, db) = await CreateService(10m, 4.00m);

        var result = await service.Register(new StockAdjustmentRequest
        {
            ProductId = 1,
            Direction = "entrada",
            Quantity = 10m,
            UnitCost = 6.00m
        }, createdById: 2);

        Assert.Equal(5.00m, result.Adjustment!.AverageCost);
        Assert.Equal(5.00m, (await db.StockBalances.SingleAsync()).AverageCost);
    }

    private static async Task<(StockAdjustmentService Service, AppDbContext Db)> CreateService(decimal quantity, decimal average)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        db.Roles.Add(new Role { Id = 2, Code = "gerente", Name = "Gerente" });
        db.Users.Add(new User { Id = 2, Name = "Bruno", Email = "bruno@salgados.com", PasswordHash = "hash", RoleId = 2, IsActive = true });
        db.Products.Add(new Product { Id = 1, Name = "Farinha", Kind = "materia_prima", Unit = "kg" });
        db.StockBalances.Add(new StockBalance { ProductId = 1, Quantity = quantity, AverageCost = average });
        await db.SaveChangesAsync();
        return (new StockAdjustmentService(db, new StockPostingService(db)), db);
    }
}
