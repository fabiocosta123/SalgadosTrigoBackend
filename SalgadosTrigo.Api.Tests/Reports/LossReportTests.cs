using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Catalog;
using SalgadosTrigo.Api.Entities.Identity;
using SalgadosTrigo.Api.Entities.Production;
using SalgadosTrigo.Api.Services.Reports;

namespace SalgadosTrigo.Api.Tests.Reports;

public class LossReportTests
{
    [Fact]
    public async Task Copied_expected_loss_stays_and_null_actual_loss_stays_empty()
    {
        var (service, db) = await CreateService();
        var parameter = await db.Parameters.SingleAsync(item => item.Key == "perda_producao_percent");
        parameter.Value = "20";
        await db.SaveChangesAsync();

        var rows = await service.Loss(new DateOnly(2026, 12, 22), new DateOnly(2026, 12, 22));

        Assert.Equal(2, rows.Count);
        var empty = rows.Single(row => row.ProductionOrderId == 1);
        Assert.Equal(12.5m, empty.ExpectedLossPercent);
        Assert.Null(empty.ActualLossQuantity);
        var recorded = rows.Single(row => row.ProductionOrderId == 2);
        Assert.Equal(12.5m, recorded.ExpectedLossPercent);
        Assert.Equal(1.5m, recorded.ActualLossQuantity);
    }

    private static async Task<(ProductionReportService Service, AppDbContext Db)> CreateService()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        db.Roles.Add(new Role { Id = 2, Code = "funcionario", Name = "Funcionário" });
        db.Users.Add(new User { Id = 2, Name = "Bia", Email = "bia@salgados.com", PasswordHash = "hash", RoleId = 2, IsActive = true });
        db.Products.Add(new Product { Id = 3, Name = "Coxinha", Kind = "produto_acabado", Unit = "un", CurrentSalePrice = 8.50m });
        db.Parameters.Add(new Parameter { Key = "perda_producao_percent", Value = "12.5" });
        var day = new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);
        db.ProductionOrders.AddRange(
            new ProductionOrder
            {
                Id = 1,
                FinishedProductId = 3,
                QuantityProduced = 20m,
                ExpectedLossPercent = 12.5m,
                ActualLossQuantity = null,
                CreatedById = 2,
                CreatedAt = day
            },
            new ProductionOrder
            {
                Id = 2,
                FinishedProductId = 3,
                QuantityProduced = 20m,
                ExpectedLossPercent = 12.5m,
                ActualLossQuantity = 1.5m,
                CreatedById = 2,
                CreatedAt = day
            });
        await db.SaveChangesAsync();
        return (new ProductionReportService(db), db);
    }
}
