using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Authorization;
using SalgadosTrigo.Api.Controllers.Stock;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Catalog;
using SalgadosTrigo.Api.Entities.Identity;
using SalgadosTrigo.Api.Entities.Stock;
using SalgadosTrigo.Api.Services.Stock;

namespace SalgadosTrigo.Api.Tests.Stock;

public class FactoryFinishedStockServiceTests
{
    [Fact]
    public async Task Factory_query_returns_finished_balance_and_last_production_cost()
    {
        var service = await CreateService();

        var rows = await service.List();

        var row = Assert.Single(rows);
        Assert.Equal(2L, row.ProductId);
        Assert.Equal(12m, row.Quantity);
        Assert.Equal(1.25m, row.LastProductionCost);
    }

    [Fact]
    public void Seller_is_refused_on_the_factory_query()
    {
        var authorize = typeof(FactoryFinishedStockController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .Cast<AuthorizeAttribute>()
            .Single();

        Assert.Equal(RolePolicies.Costs, authorize.Policy);
    }

    private static async Task<FactoryFinishedStockService> CreateService()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        db.Roles.Add(new Role { Id = 4, Code = "vendedor", Name = "Vendedor" });
        db.Users.Add(new User { Id = 4, Name = "Ana", Email = "ana@salgados.com", PasswordHash = "hash", RoleId = 4, IsActive = true });
        db.Products.AddRange(
            new Product { Id = 1, Name = "Farinha", Kind = "materia_prima", Unit = "kg" },
            new Product { Id = 2, Name = "Coxinha", Kind = "produto_acabado", Unit = "un" });
        db.StockBalances.Add(new StockBalance { ProductId = 2, Quantity = 12m });
        db.StockMovements.AddRange(
            new StockMovement
            {
                ProductId = 2,
                Direction = "entrada",
                Quantity = 20m,
                Reason = "producao_entrada",
                UnitCost = 1.00m,
                BalanceAfter = 20m,
                CreatedById = 4,
                CreatedAt = new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero)
            },
            new StockMovement
            {
                ProductId = 2,
                Direction = "entrada",
                Quantity = 12m,
                Reason = "producao_entrada",
                UnitCost = 1.25m,
                BalanceAfter = 12m,
                CreatedById = 4,
                CreatedAt = new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero)
            });
        await db.SaveChangesAsync();
        return new FactoryFinishedStockService(db);
    }
}
