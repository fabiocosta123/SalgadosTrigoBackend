using Microsoft.AspNetCore.Authorization;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Authorization;
using SalgadosTrigo.Api.Contracts.Production;
using SalgadosTrigo.Api.Controllers.Production;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Catalog;
using SalgadosTrigo.Api.Entities.Identity;
using SalgadosTrigo.Api.Entities.Production;
using SalgadosTrigo.Api.Entities.Stock;
using SalgadosTrigo.Api.Services.Production;
using SalgadosTrigo.Api.Services.Stock;

namespace SalgadosTrigo.Api.Tests.Production;

public class ProductionOrderServiceTests
{
    [Fact]
    public async Task Register_saves_order_consumption_and_balances()
    {
        var (service, db) = await CreateService();

        var result = await service.Register(new ProductionOrderRequest
        {
            FinishedProductId = 3,
            Quantity = 20m
        }, createdById: 2);

        Assert.NotNull(result.Order);
        Assert.Equal(20m, result.Order.QuantityProduced);
        Assert.Equal(12.5m, result.Order.ExpectedLossPercent);
        Assert.Null(result.Order.ActualLossQuantity);
        Assert.Equal(3m, result.Order.Consumptions.Single().QuantityConsumed);
        Assert.Equal(1L, result.Order.Consumptions.Single().RawMaterialId);
        Assert.Equal(4.20m, result.Order.Consumptions.Single().UnitCost);

        Assert.Equal(2m, (await db.StockBalances.SingleAsync(balance => balance.ProductId == 1)).Quantity);
        Assert.Equal(20m, (await db.StockBalances.SingleAsync(balance => balance.ProductId == 3)).Quantity);

        var movements = await db.StockMovements
            .Where(movement => movement.ReferenceType == "production_order")
            .OrderBy(movement => movement.Id)
            .ToListAsync();
        Assert.Equal("saida", movements[0].Direction);
        Assert.Equal("producao_consumo", movements[0].Reason);
        Assert.Equal("entrada", movements[1].Direction);
        Assert.Equal("producao_entrada", movements[1].Reason);
        Assert.All(movements, movement => Assert.Equal(result.Order.Id, movement.ReferenceId));
    }

    [Fact]
    public async Task Raw_material_is_refused()
    {
        var (service, db) = await CreateService();

        var result = await service.Register(new ProductionOrderRequest
        {
            FinishedProductId = 1,
            Quantity = 10m
        }, createdById: 2);

        Assert.Null(result.Order);
        Assert.Equal("A produção deve ser de um produto acabado.", result.Error);
        Assert.Equal(0, await db.ProductionOrders.CountAsync());
        Assert.Equal(0, await db.StockMovements.CountAsync(movement => movement.Reason == "producao_entrada"));
    }

    [Fact]
    public async Task Insufficient_raw_material_writes_nothing()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;

        await using (var db = new AppDbContext(options))
        {
            await db.Database.EnsureCreatedAsync();
            await Seed(db, includeParameter: false);
            var service = new ProductionOrderService(db, new ProductionPostingService(db, new StockPostingService(db)));

            var result = await service.Register(new ProductionOrderRequest
            {
                FinishedProductId = 3,
                Quantity = 100m
            }, createdById: 2);

            Assert.Equal("O saldo não pode ficar negativo.", result.Error);
        }

        await using var check = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
        Assert.Equal(0, await check.ProductionOrders.CountAsync());
        Assert.Equal(0, await check.ProductionConsumptions.CountAsync());
        Assert.Equal(5m, (await check.StockBalances.SingleAsync()).Quantity);
        Assert.Equal(0, await check.StockMovements.CountAsync(movement => movement.ReferenceType == "production_order"));
    }

    [Fact]
    public void Seller_is_refused_by_the_production_policy()
    {
        var authorize = typeof(ProductionOrdersController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .Cast<AuthorizeAttribute>()
            .Single();

        Assert.Equal(RolePolicies.Costs, authorize.Policy);
    }

    private static async Task<(ProductionOrderService Service, AppDbContext Db)> CreateService()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        db.Roles.Add(new Role { Id = 2, Code = "gerente", Name = "Gerente" });
        await Seed(db, includeParameter: true);
        var service = new ProductionOrderService(db, new ProductionPostingService(db, new StockPostingService(db)));
        return (service, db);
    }

    private static async Task Seed(AppDbContext db, bool includeParameter)
    {
        db.Users.Add(new User
        {
            Id = 2,
            Name = "Bruno",
            Email = "bruno@salgados.com",
            PasswordHash = "hash",
            RoleId = 2,
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow
        });
        db.Products.AddRange(
            new Product { Id = 1, Name = "Farinha", Kind = "materia_prima", Unit = "kg", CreatedAt = DateTimeOffset.UtcNow },
            new Product { Id = 3, Name = "Coxinha", Kind = "produto_acabado", Unit = "un", CreatedAt = DateTimeOffset.UtcNow });
        db.Recipes.Add(new Recipe
        {
            Id = 1,
            FinishedProductId = 3,
            YieldQuantity = 10m,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        db.RecipeItems.Add(new RecipeItem { RecipeId = 1, RawMaterialId = 1, Quantity = 1.5m });
        db.StockBalances.Add(new StockBalance
        {
            ProductId = 1,
            Quantity = 5m,
            UpdatedAt = DateTimeOffset.UtcNow
        });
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
        if (includeParameter)
        {
            db.Parameters.Add(new Parameter
            {
                Key = "perda_producao_percent",
                Value = "12.5",
                UpdatedAt = DateTimeOffset.UtcNow
            });
        }

        await db.SaveChangesAsync();
    }
}