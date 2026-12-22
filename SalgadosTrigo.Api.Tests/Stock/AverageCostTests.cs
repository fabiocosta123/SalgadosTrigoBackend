using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Contracts.Stock;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Catalog;
using SalgadosTrigo.Api.Entities.Identity;
using SalgadosTrigo.Api.Services.Stock;

namespace SalgadosTrigo.Api.Tests.Stock;

public class AverageCostTests
{
    [Fact]
    public async Task Purchase_with_zero_balance_sets_the_entry_cost()
    {
        var (stock, db) = await CreateService();

        await stock.Post(Entry(10m, 4.00m));

        Assert.Equal(4.00m, (await db.StockBalances.SingleAsync()).AverageCost);
    }

    [Fact]
    public async Task Second_purchase_weights_the_average_and_exit_does_not_change_it()
    {
        var (stock, db) = await CreateService();
        await stock.Post(Entry(10m, 4.00m));
        await stock.Post(Entry(10m, 6.00m));

        Assert.Equal(5.00m, (await db.StockBalances.SingleAsync()).AverageCost);

        await stock.Post(new StockPosting
        {
            ProductId = 1,
            Direction = "saida",
            Quantity = 2m,
            Reason = "producao_consumo",
            CreatedById = 2
        });

        Assert.Equal(5.00m, (await db.StockBalances.SingleAsync()).AverageCost);
        Assert.Equal(18m, (await db.StockBalances.SingleAsync()).Quantity);
    }

    private static StockPosting Entry(decimal quantity, decimal unitCost)
    {
        return new StockPosting
        {
            ProductId = 1,
            Direction = "entrada",
            Quantity = quantity,
            Reason = "compra",
            UnitCost = unitCost,
            CreatedById = 2
        };
    }

    private static async Task<(StockPostingService Stock, AppDbContext Db)> CreateService()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        db.Roles.Add(new Role { Id = 2, Code = "gerente", Name = "Gerente" });
        db.Users.Add(new User { Id = 2, Name = "Bruno", Email = "bruno@salgados.com", PasswordHash = "hash", RoleId = 2, IsActive = true });
        db.Products.Add(new Product { Id = 1, Name = "Farinha", Kind = "materia_prima", Unit = "kg" });
        await db.SaveChangesAsync();
        return (new StockPostingService(db), db);
    }
}
