using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Catalog;
using SalgadosTrigo.Api.Entities.Identity;
using SalgadosTrigo.Api.Entities.Stock;
using SalgadosTrigo.Api.Services.Reports;

namespace SalgadosTrigo.Api.Tests.Reports;

public class SupplierCostTests
{
    [Fact]
    public async Task Highest_supplier_sum_comes_first_and_stock_stays()
    {
        var (service, db) = await CreateService();
        var before = await db.StockBalances.SingleAsync();

        var rows = await service.SupplierCost(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31));

        Assert.Equal(2, rows.Count);
        Assert.Equal(2L, rows[0].SupplierId);
        Assert.Equal(200m, rows[0].TotalAmount);
        Assert.Equal(1L, rows[1].SupplierId);
        Assert.Equal(150m, rows[1].TotalAmount);

        var after = await db.StockBalances.SingleAsync();
        Assert.Equal(before.Quantity, after.Quantity);
        Assert.Equal(before.AverageCost, after.AverageCost);
        Assert.Equal(1, await db.StockBalances.CountAsync());
        Assert.Equal(0, await db.StockMovements.CountAsync());
    }

    private static async Task<(PurchaseReportService Service, AppDbContext Db)> CreateService()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        db.Roles.Add(new Role { Id = 2, Code = "funcionario", Name = "Funcionário" });
        db.Users.Add(new User { Id = 2, Name = "Bia", Email = "bia@salgados.com", PasswordHash = "hash", RoleId = 2, IsActive = true });
        db.Suppliers.AddRange(
            new Supplier { Id = 1, Name = "Moinho Norte", CreatedById = 2, IsActive = true },
            new Supplier { Id = 2, Name = "Laticínio Sul", CreatedById = 2, IsActive = true });
        db.Products.Add(new Product { Id = 1, Name = "Farinha", Kind = "materia_prima", Unit = "kg" });
        db.StockBalances.Add(new StockBalance { ProductId = 1, Quantity = 12m, AverageCost = 4.20m });
        db.PurchaseEntries.AddRange(
            Entry(1, 1, new DateOnly(2026, 12, 10), 100m),
            Entry(2, 1, new DateOnly(2026, 12, 20), 50m),
            Entry(3, 2, new DateOnly(2026, 12, 15), 200m),
            Entry(4, 2, new DateOnly(2026, 11, 30), 80m));
        await db.SaveChangesAsync();
        return (new PurchaseReportService(db), db);
    }

    private static PurchaseEntry Entry(long id, long supplierId, DateOnly date, decimal total)
    {
        return new PurchaseEntry
        {
            Id = id,
            SupplierId = supplierId,
            EntryDate = date,
            TotalAmount = total,
            CreatedById = 2,
            CreatedAt = new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero)
        };
    }
}
