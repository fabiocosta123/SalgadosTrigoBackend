using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Catalog;
using SalgadosTrigo.Api.Entities.Finance;
using SalgadosTrigo.Api.Entities.Identity;
using SalgadosTrigo.Api.Entities.Sales;
using SalgadosTrigo.Api.Entities.Stock;
using SalgadosTrigo.Api.Services.Production;
using SalgadosTrigo.Api.Services.Reports;
using SalgadosTrigo.Api.Services.Stock;

namespace SalgadosTrigo.Api.Tests.Reports;

public class DailyBoardServiceTests
{
    [Fact]
    public async Task Board_counts_confirmed_sales_open_drafts_and_low_stock_without_writing()
    {
        var (service, db) = await CreateService();
        var orders = await db.Orders.CountAsync();
        var balances = await db.StockBalances.CountAsync();
        var receivables = await db.Receivables.CountAsync();

        var board = await service.Find(new DateOnly(2026, 12, 22));

        Assert.Equal(130m, board.SalesAmount);
        Assert.Equal(2, board.SalesCount);
        Assert.Equal(2, board.OpenOrderCount);
        Assert.Equal(7.5m, Assert.Single(board.LowStock).Quantity);
        Assert.Single(board.DueSoon);
        Assert.Equal("vencido", Assert.Single(board.Overdue).Status);
        Assert.Equal(orders, await db.Orders.CountAsync());
        Assert.Equal(balances, await db.StockBalances.CountAsync());
        Assert.Equal(receivables, await db.Receivables.CountAsync());
        Assert.Equal(7.5m, (await db.StockBalances.SingleAsync(balance => balance.ProductId == 2)).Quantity);
    }

    private static async Task<(DailyBoardService Service, AppDbContext Db)> CreateService()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        db.Roles.Add(new Role { Id = 4, Code = "vendedor", Name = "Vendedor" });
        db.Users.Add(new User { Id = 4, Name = "Ana", Email = "ana@salgados.com", PasswordHash = "hash", RoleId = 4, IsActive = true });
        db.Customers.Add(new Customer { Id = 1, Name = "Mercado Silva", Segment = "atacado", CreatedById = 4, IsActive = true });
        db.Products.Add(new Product
        {
            Id = 2,
            Name = "Coxinha",
            Kind = "produto_acabado",
            Unit = "un",
            MinimumQuantity = 20m,
            CurrentSalePrice = 8.50m
        });
        db.StockBalances.Add(new StockBalance { ProductId = 2, Quantity = 7.5m });
        var today = new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);
        db.Orders.AddRange(
            Order(1, "confirmado", today, 90m),
            Order(2, "rascunho", today, 100m),
            Order(3, "confirmado", today, 40m));
        db.OrderItems.AddRange(
            Item(1, 1, 10m),
            Item(2, 2, 10m),
            Item(3, 3, 4m));
        db.StockMovements.Add(new StockMovement
        {
            ProductId = 2,
            Direction = "saida",
            Quantity = 4m,
            Reason = "venda",
            ReferenceType = "order",
            ReferenceId = 3,
            BalanceAfter = 7.5m,
            CreatedById = 4,
            CreatedAt = today
        });
        db.Receivables.AddRange(
            Receivable(1, 1, new DateOnly(2026, 12, 25), "aberto"),
            Receivable(2, 3, new DateOnly(2026, 12, 1), "aberto"));
        await db.SaveChangesAsync();
        return (new DailyBoardService(db, new ProductionDayService(db), new StockAlertService(db)), db);
    }

    private static Order Order(long id, string status, DateTimeOffset orderedAt, decimal total)
    {
        return new Order
        {
            Id = id,
            CustomerId = 1,
            SellerId = 4,
            Segment = "atacado",
            PaymentMethod = "boleto",
            Status = status,
            OrderedAt = orderedAt,
            ScheduledProductionDate = new DateOnly(2026, 12, 22),
            Subtotal = total,
            DiscountAmount = 0m,
            TotalAmount = total,
            CreatedAt = orderedAt
        };
    }

    private static OrderItem Item(long id, long orderId, decimal quantity)
    {
        return new OrderItem
        {
            Id = id,
            OrderId = orderId,
            ProductId = 2,
            Quantity = quantity,
            UnitPrice = 9m,
            LineTotal = quantity * 9m
        };
    }

    private static Receivable Receivable(long id, long orderId, DateOnly dueDate, string status)
    {
        return new Receivable
        {
            Id = id,
            OrderId = orderId,
            CustomerId = 1,
            Amount = 90m,
            DueDate = dueDate,
            DaysApplied = 7,
            Status = status,
            CreatedAt = new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero)
        };
    }
}
