using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SalgadosTrigo.Api.Contracts.Production;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Catalog;
using SalgadosTrigo.Api.Entities.Identity;
using SalgadosTrigo.Api.Entities.Production;
using SalgadosTrigo.Api.Entities.Stock;
using SalgadosTrigo.Api.Services.Production;
using SalgadosTrigo.Api.Services.Stock;

namespace SalgadosTrigo.Api.Tests.Production;

public class ProductionPostingServiceTests
{
    [Fact]
    public async Task Exit_and_entry_are_saved_together()
    {
        var (service, db) = await CreateService();

        var result = await service.Post(Posting());

        Assert.Null(result.Error);
        Assert.Equal(3.5m, (await db.StockBalances.SingleAsync(balance => balance.ProductId == 1)).Quantity);
        Assert.Equal(10m, (await db.StockBalances.SingleAsync(balance => balance.ProductId == 3)).Quantity);

        var movements = await db.StockMovements.OrderBy(movement => movement.Id).ToListAsync();
        Assert.Equal(2, movements.Count);
        Assert.Equal("saida", movements[0].Direction);
        Assert.Equal("producao_consumo", movements[0].Reason);
        Assert.Equal(4.20m, movements[0].UnitCost);
        Assert.Equal(3.5m, movements[0].BalanceAfter);
        Assert.Equal("entrada", movements[1].Direction);
        Assert.Equal("producao_entrada", movements[1].Reason);
        Assert.Equal(10m, movements[1].BalanceAfter);
        Assert.All(movements, movement =>
        {
            Assert.Equal("production_order", movement.ReferenceType);
            Assert.Equal(1L, movement.ReferenceId);
        });
    }

    [Fact]
    public async Task Insufficient_raw_material_writes_nothing()
    {
        var (service, db) = await CreateService();
        var posting = Posting();
        posting.Consumption[0].Quantity = 9m;

        var result = await service.Post(posting);

        Assert.Equal("O saldo não pode ficar negativo.", result.Error);
        Assert.Equal(5m, (await db.StockBalances.SingleAsync()).Quantity);
        Assert.Equal(0, await db.StockMovements.CountAsync());
    }

    [Fact]
    public async Task Finished_product_failure_rolls_back_the_raw_material()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .AddInterceptors(new FinishedEntrySaveFailure())
            .Options;

        await using (var db = new AppDbContext(options))
        {
            await db.Database.EnsureCreatedAsync();
            await Seed(db);
            var service = new ProductionPostingService(db, new StockPostingService(db));

            await Assert.ThrowsAsync<InvalidOperationException>(() => service.Post(Posting()));
        }

        await using var check = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
        Assert.Equal(5m, (await check.StockBalances.SingleAsync()).Quantity);
        Assert.Equal(0, await check.StockMovements.CountAsync());
    }

    private static ProductionPosting Posting()
    {
        return new ProductionPosting
        {
            ProductionOrderId = 1,
            FinishedProductId = 3,
            Quantity = 10m,
            CreatedById = 2,
            Consumption =
            [
                new ProductionConsumptionPosting
                {
                    RawMaterialId = 1,
                    Quantity = 1.5m,
                    UnitCost = 4.20m
                }
            ]
        };
    }

    private static async Task<(ProductionPostingService Service, AppDbContext Db)> CreateService()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        db.Roles.Add(new Role { Id = 2, Code = "gerente", Name = "Gerente" });
        await Seed(db);
        return (new ProductionPostingService(db, new StockPostingService(db)), db);
    }

    private static async Task Seed(AppDbContext db)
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
            new Product { Id = 3, Name = "Coxinha", Kind = "produto_acabado", Unit = "un", CreatedAt = DateTimeOffset.UtcNow }
        );
        db.StockBalances.Add(new StockBalance
        {
            ProductId = 1,
            Quantity = 5m,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        db.ProductionOrders.Add(new ProductionOrder
        {
            Id = 1,
            FinishedProductId = 3,
            QuantityProduced = 10m,
            ExpectedLossPercent = 10m,
            CreatedById = 2,
            CreatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();
    }

    private sealed class FinishedEntrySaveFailure : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            var finishedEntry = eventData.Context!.ChangeTracker
                .Entries<StockMovement>()
                .Any(entry => entry.State == EntityState.Added && entry.Entity.Reason == "producao_entrada");
            if (finishedEntry)
            {
                throw new InvalidOperationException("falha no movimento");
            }

            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }
    }
}