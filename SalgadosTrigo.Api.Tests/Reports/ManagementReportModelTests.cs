using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Sales;
using SalgadosTrigo.Api.Entities.Stock;

namespace SalgadosTrigo.Api.Tests.Reports;

public class ManagementReportModelTests
{
    [Fact]
    public void Management_reports_add_no_table_and_no_index()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=salgadostrigo_model;Username=model;Password=model")
            .Options;
        using var context = new AppDbContext(options);
        var model = context.GetService<IDesignTimeModel>().Model;
        var tables = model.GetEntityTypes().Select(entity => entity.GetTableName()).OrderBy(name => name).ToArray();

        Assert.DoesNotContain("management_reports", tables);
        Assert.DoesNotContain("reports", tables);
        Assert.Contains("orders", tables);
        Assert.Contains("purchase_entries", tables);
        Assert.Contains("production_orders", tables);

        var orderIndexes = model.FindEntityType(typeof(Order))!.GetIndexes()
            .Select(index => string.Join(",", index.Properties.Select(property => property.Name)))
            .ToArray();
        Assert.Contains("Status,OrderedAt", orderIndexes);
        Assert.Contains("SellerId,OrderedAt", orderIndexes);

        var movementIndexes = model.FindEntityType(typeof(StockMovement))!.GetIndexes()
            .Select(index => string.Join(",", index.Properties.Select(property => property.Name)))
            .ToArray();
        Assert.Contains("ProductId,CreatedAt", movementIndexes);
    }
}
