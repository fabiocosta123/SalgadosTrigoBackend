using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Sales;

namespace SalgadosTrigo.Api.Tests.Sales;

public class OrderModelTests
{
    private readonly IEntityType _order;
    private readonly IEntityType _item;

    public OrderModelTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=salgadostrigo_model;Username=model;Password=model")
            .Options;

        using var context = new AppDbContext(options);
        var model = context.GetService<IDesignTimeModel>().Model;
        _order = model.FindEntityType(typeof(Order))!;
        _item = model.FindEntityType(typeof(OrderItem))!;
    }

    [Fact]
    public void Orders_keep_the_sale_totals_and_an_optional_cancellation()
    {
        Assert.Equal("orders", _order.GetTableName());
        Assert.Equal(20, _order.FindProperty(nameof(Order.Segment))!.GetMaxLength());
        Assert.Equal(20, _order.FindProperty(nameof(Order.PaymentMethod))!.GetMaxLength());
        Assert.Equal(20, _order.FindProperty(nameof(Order.Status))!.GetMaxLength());

        var discount = _order.FindProperty(nameof(Order.DiscountAmount))!;
        Assert.Equal(14, discount.GetPrecision());
        Assert.Equal(2, discount.GetScale());
        Assert.Equal(0m, discount.GetDefaultValue());

        var total = _order.FindProperty(nameof(Order.TotalAmount))!;
        Assert.Equal(14, total.GetPrecision());
        Assert.Equal(2, total.GetScale());

        Assert.True(_order.FindProperty(nameof(Order.CancelledAt))!.IsNullable);
        Assert.True(_order.FindProperty(nameof(Order.RequestedDeliveryDate))!.IsNullable);
        Assert.True(_order.FindProperty(nameof(Order.ScheduledProductionDate))!.IsNullable);
        Assert.Equal("date", _order.FindProperty(nameof(Order.RequestedDeliveryDate))!.GetColumnType());
        Assert.Equal("date", _order.FindProperty(nameof(Order.ScheduledProductionDate))!.GetColumnType());
        Assert.Equal("now()", _order.FindProperty(nameof(Order.CreatedAt))!.GetDefaultValueSql());

        Assert.Equal(
            DeleteBehavior.Restrict,
            _order.GetForeignKeys().Single(key => key.Properties.Single().Name == nameof(Order.CustomerId)).DeleteBehavior);
        Assert.Equal(
            DeleteBehavior.Restrict,
            _order.GetForeignKeys().Single(key => key.Properties.Single().Name == nameof(Order.SellerId)).DeleteBehavior);
    }

    [Fact]
    public void Order_items_freeze_price_and_cost_for_one_product_per_order()
    {
        Assert.Equal("order_items", _item.GetTableName());

        var quantity = _item.FindProperty(nameof(OrderItem.Quantity))!;
        Assert.Equal(14, quantity.GetPrecision());
        Assert.Equal(3, quantity.GetScale());

        var price = _item.FindProperty(nameof(OrderItem.UnitPrice))!;
        Assert.Equal(14, price.GetPrecision());
        Assert.Equal(2, price.GetScale());

        var cost = _item.FindProperty(nameof(OrderItem.UnitCost))!;
        Assert.True(cost.IsNullable);
        Assert.Equal(14, cost.GetPrecision());
        Assert.Equal(2, cost.GetScale());

        var unique = Assert.Single(_item.GetIndexes(), index => index.IsUnique);
        Assert.Equal(
            new[] { nameof(OrderItem.OrderId), nameof(OrderItem.ProductId) },
            unique.Properties.Select(property => property.Name).ToArray());

        Assert.Equal(
            DeleteBehavior.Cascade,
            _item.GetForeignKeys().Single(key => key.Properties.Single().Name == nameof(OrderItem.OrderId)).DeleteBehavior);
        Assert.Equal(
            DeleteBehavior.Restrict,
            _item.GetForeignKeys().Single(key => key.Properties.Single().Name == nameof(OrderItem.ProductId)).DeleteBehavior);
    }
}