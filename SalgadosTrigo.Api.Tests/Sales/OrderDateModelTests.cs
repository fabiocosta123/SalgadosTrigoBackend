using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Sales;
using SalgadosTrigo.Api.Entities.Stock;

namespace SalgadosTrigo.Api.Tests.Sales;

public class OrderDateModelTests
{
    private readonly IModel _model;

    public OrderDateModelTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=salgadostrigo_model;Username=model;Password=model")
            .Options;

        using var context = new AppDbContext(options);
        _model = context.GetService<IDesignTimeModel>().Model;
    }

    [Fact]
    public void Delivery_and_production_dates_are_optional()
    {
        var order = _model.FindEntityType(typeof(Order))!;

        Assert.True(order.FindProperty(nameof(Order.RequestedDeliveryDate))!.IsNullable);
        Assert.True(order.FindProperty(nameof(Order.ScheduledProductionDate))!.IsNullable);
        Assert.Equal("orders", order.GetTableName());
        Assert.Equal("order_items", _model.FindEntityType(typeof(OrderItem))!.GetTableName());
        Assert.Equal("stock_balances", _model.FindEntityType(typeof(StockBalance))!.GetTableName());
        Assert.Equal("stock_movements", _model.FindEntityType(typeof(StockMovement))!.GetTableName());
    }
}
