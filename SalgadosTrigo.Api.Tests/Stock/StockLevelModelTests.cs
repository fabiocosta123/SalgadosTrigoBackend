using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Catalog;
using SalgadosTrigo.Api.Entities.Stock;

namespace SalgadosTrigo.Api.Tests.Stock;

public class StockLevelModelTests
{
    private readonly IModel _model;

    public StockLevelModelTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=salgadostrigo_model;Username=model;Password=model")
            .Options;

        using var context = new AppDbContext(options);
        _model = context.GetService<IDesignTimeModel>().Model;
    }

    [Fact]
    public void Minimum_quantity_and_average_cost_are_optional()
    {
        var product = _model.FindEntityType(typeof(Product))!;
        var balance = _model.FindEntityType(typeof(StockBalance))!;

        var minimum = product.FindProperty(nameof(Product.MinimumQuantity))!;
        Assert.True(minimum.IsNullable);
        Assert.Equal(14, minimum.GetPrecision());
        Assert.Equal(3, minimum.GetScale());

        var average = balance.FindProperty(nameof(StockBalance.AverageCost))!;
        Assert.True(average.IsNullable);
        Assert.Equal(14, average.GetPrecision());
        Assert.Equal(2, average.GetScale());

        Assert.Equal("stock_balances", balance.GetTableName());
        Assert.Equal("stock_movements", _model.FindEntityType(typeof(StockMovement))!.GetTableName());
    }
}
