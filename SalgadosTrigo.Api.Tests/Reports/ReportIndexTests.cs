using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Catalog;
using SalgadosTrigo.Api.Entities.Finance;
using SalgadosTrigo.Api.Entities.Sales;
using SalgadosTrigo.Api.Entities.Stock;

namespace SalgadosTrigo.Api.Tests.Reports;

public class ReportIndexTests
{
    private readonly IModel _model;

    public ReportIndexTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=salgadostrigo_model;Username=model;Password=model")
            .Options;

        using var context = new AppDbContext(options);
        _model = context.GetService<IDesignTimeModel>().Model;
    }

    [Fact]
    public void Report_indexes_exist_and_no_report_table_is_created()
    {
        var tables = _model.GetEntityTypes().Select(entity => entity.GetTableName()).ToArray();
        Assert.DoesNotContain("reports", tables);

        Assert.Contains(Index(typeof(Order)), names => names.SequenceEqual(["CustomerId", "OrderedAt"]));
        Assert.Contains(Index(typeof(Order)), names => names.SequenceEqual(["SellerId", "OrderedAt"]));
        Assert.Contains(Index(typeof(Order)), names => names.SequenceEqual(["Status", "OrderedAt"]));
        Assert.Contains(Index(typeof(OrderItem)), names => names.SequenceEqual(["ProductId"]));
        Assert.Contains(Index(typeof(Receivable)), names => names.SequenceEqual(["CustomerId", "Status", "DueDate"]));
        Assert.Contains(Index(typeof(StockMovement)), names => names.SequenceEqual(["ProductId", "CreatedAt"]));
        Assert.Contains(Index(typeof(Customer)), names => names.SequenceEqual(["Segment", "City"]));
    }

    private IEnumerable<string[]> Index(Type entity)
    {
        return _model.FindEntityType(entity)!.GetIndexes()
            .Select(index => index.Properties.Select(property => property.Name).ToArray());
    }
}
