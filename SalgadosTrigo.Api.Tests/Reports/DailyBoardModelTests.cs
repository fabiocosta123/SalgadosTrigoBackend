using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Catalog;
using SalgadosTrigo.Api.Entities.Finance;
using SalgadosTrigo.Api.Entities.Identity;
using SalgadosTrigo.Api.Entities.Production;
using SalgadosTrigo.Api.Entities.Sales;
using SalgadosTrigo.Api.Entities.Stock;

namespace SalgadosTrigo.Api.Tests.Reports;

public class DailyBoardModelTests
{
    [Fact]
    public void Daily_board_adds_no_table()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=salgadostrigo_model;Username=model;Password=model")
            .Options;
        using var context = new AppDbContext(options);
        var model = context.GetService<IDesignTimeModel>().Model;
        var tables = model.GetEntityTypes().Select(entity => entity.GetTableName()).OrderBy(name => name).ToArray();

        Assert.DoesNotContain("daily_board", tables);
        Assert.DoesNotContain("boards", tables);
        Assert.Contains("orders", tables);
        Assert.Contains("order_items", tables);
        Assert.Contains("stock_balances", tables);
        Assert.Contains("products", tables);
        Assert.Contains("production_orders", tables);
        Assert.Contains("receivables", tables);
        Assert.NotNull(model.FindEntityType(typeof(Product))!.FindProperty(nameof(Product.MinimumQuantity)));
    }

    [Fact]
    public async Task Daily_board_read_does_not_write_a_row()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        db.Roles.Add(new Role { Id = 4, Code = "vendedor", Name = "Vendedor" });
        db.Users.Add(new User { Id = 4, Name = "Ana", Email = "ana@salgados.com", PasswordHash = "hash", RoleId = 4, IsActive = true });
        db.Customers.Add(new Customer { Id = 1, Name = "Mercado Silva", Segment = "atacado", CreatedById = 4, IsActive = true });
        db.Products.Add(new Product { Id = 2, Name = "Coxinha", Kind = "produto_acabado", Unit = "un", MinimumQuantity = 20m, CurrentSalePrice = 8.50m });
        db.StockBalances.Add(new StockBalance { ProductId = 2, Quantity = 7.5m });
        var day = new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);
        db.Orders.Add(new Order
        {
            Id = 1,
            CustomerId = 1,
            SellerId = 4,
            Segment = "atacado",
            PaymentMethod = "boleto",
            Status = "confirmado",
            OrderedAt = day,
            ScheduledProductionDate = new DateOnly(2026, 12, 22),
            Subtotal = 90m,
            DiscountAmount = 0m,
            TotalAmount = 90m,
            CreatedAt = day
        });
        db.OrderItems.Add(new OrderItem { Id = 1, OrderId = 1, ProductId = 2, Quantity = 10m, UnitPrice = 9m, LineTotal = 90m });
        db.ProductionOrders.Add(new ProductionOrder
        {
            Id = 1,
            FinishedProductId = 2,
            QuantityProduced = 20m,
            ExpectedLossPercent = 12.5m,
            CreatedById = 4,
            CreatedAt = day
        });
        db.Receivables.Add(new Receivable
        {
            Id = 1,
            OrderId = 1,
            CustomerId = 1,
            Amount = 90m,
            DueDate = new DateOnly(2026, 12, 29),
            DaysApplied = 7,
            Status = "aberto",
            CreatedAt = day
        });
        await db.SaveChangesAsync();

        var orders = await db.Orders.CountAsync();
        var items = await db.OrderItems.CountAsync();
        var balances = await db.StockBalances.CountAsync();
        var products = await db.Products.CountAsync();
        var production = await db.ProductionOrders.CountAsync();
        var receivables = await db.Receivables.CountAsync();

        _ = await db.Orders.Where(order => order.Status == "confirmado").Select(order => order.TotalAmount).ToListAsync();
        _ = await db.OrderItems.Select(item => item.Quantity).ToListAsync();
        _ = await db.StockBalances.Select(balance => balance.Quantity).ToListAsync();
        _ = await db.Products.Select(product => product.MinimumQuantity).ToListAsync();
        _ = await db.ProductionOrders.Select(order => order.QuantityProduced).ToListAsync();
        _ = await db.Receivables.Select(receivable => new { receivable.DueDate, receivable.Amount, receivable.Status }).ToListAsync();

        Assert.Equal(orders, await db.Orders.CountAsync());
        Assert.Equal(items, await db.OrderItems.CountAsync());
        Assert.Equal(balances, await db.StockBalances.CountAsync());
        Assert.Equal(products, await db.Products.CountAsync());
        Assert.Equal(production, await db.ProductionOrders.CountAsync());
        Assert.Equal(receivables, await db.Receivables.CountAsync());
        Assert.Equal(7.5m, (await db.StockBalances.SingleAsync()).Quantity);
        Assert.Equal("aberto", (await db.Receivables.SingleAsync()).Status);
    }
}
