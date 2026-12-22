using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Contracts.Sales;
using SalgadosTrigo.Api.Controllers.Sales;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Catalog;
using SalgadosTrigo.Api.Entities.Identity;
using SalgadosTrigo.Api.Entities.Stock;
using SalgadosTrigo.Api.Services.Sales;
using SalgadosTrigo.Api.Services.Finance;
using SalgadosTrigo.Api.Services.Stock;

namespace SalgadosTrigo.Api.Tests.Sales;

public class OrderServiceTests
{
    [Fact]
    public async Task Order_freezes_price_cost_and_the_customer_segment()
    {
        var (service, db) = await CreateService();

        var result = await service.Register(new OrderRequest
        {
            CustomerId = 1,
            PaymentMethod = "pix",
            Status = "confirmado",
            DiscountAmount = 9m,
            Items =
            [
                new OrderItemRequest { ProductId = 2, Quantity = 10m },
                new OrderItemRequest { ProductId = 3, Quantity = 2m }
            ]
        }, sellerId: 4);

        Assert.NotNull(result.Order);
        Assert.Equal(1L, result.Order.CustomerId);
        Assert.Equal(4L, result.Order.SellerId);
        Assert.Equal("atacado", result.Order.Segment);
        Assert.Equal("pix", result.Order.PaymentMethod);
        Assert.Equal("confirmado", result.Order.Status);
        Assert.Equal(99m, result.Order.Subtotal);
        Assert.Equal(9m, result.Order.DiscountAmount);
        Assert.Equal(90m, result.Order.TotalAmount);
        Assert.Equal(result.Order.CreatedAt, result.Order.OrderedAt);
        Assert.Null(result.Order.CancelledAt);

        var coxinha = result.Order.Items.Single(item => item.ProductId == 2);
        Assert.Equal(8.50m, coxinha.UnitPrice);
        Assert.Equal(85m, coxinha.LineTotal);
        var pastel = result.Order.Items.Single(item => item.ProductId == 3);
        Assert.Equal(7m, pastel.UnitPrice);
        Assert.Equal(14m, pastel.LineTotal);

        var stored = await db.OrderItems.OrderBy(item => item.ProductId).ToListAsync();
        Assert.Equal(1.25m, stored.Single(item => item.ProductId == 2).UnitCost);
        Assert.Null(stored.Single(item => item.ProductId == 3).UnitCost);
        Assert.Equal(2m, (await db.StockBalances.SingleAsync(balance => balance.ProductId == 2)).Quantity);
        Assert.Equal(10m, (await db.StockMovements.SingleAsync(movement => movement.ReferenceType == "order" && movement.ProductId == 2)).Quantity);
    }

    [Fact]
    public async Task Raw_material_is_refused()
    {
        var (service, db) = await CreateService();

        var result = await service.Register(new OrderRequest
        {
            CustomerId = 1,
            PaymentMethod = "dinheiro",
            Status = "confirmado",
            Items = [new OrderItemRequest { ProductId = 1, Quantity = 1m }]
        }, sellerId: 4);

        Assert.Null(result.Order);
        Assert.Equal("O item do pedido só aceita produto acabado.", result.Error);
        Assert.Equal(0, await db.Orders.CountAsync());
        Assert.Equal(0, await db.OrderItems.CountAsync());
    }

    [Fact]
    public async Task Repeated_product_is_refused()
    {
        var (service, db) = await CreateService();

        var result = await service.Register(new OrderRequest
        {
            CustomerId = 1,
            PaymentMethod = "dinheiro",
            Status = "rascunho",
            Items =
            [
                new OrderItemRequest { ProductId = 2, Quantity = 1m },
                new OrderItemRequest { ProductId = 2, Quantity = 2m }
            ]
        }, sellerId: 4);

        Assert.Null(result.Order);
        Assert.Equal("Este produto já está no pedido.", result.Error);
        Assert.Equal(0, await db.Orders.CountAsync());
    }

    [Fact]
    public async Task Draft_and_cancelled_stay_out_of_confirmed_sales()
    {
        var (service, _) = await CreateService();
        await service.Register(Request("rascunho"), sellerId: 4);
        var confirmed = await service.Register(Request("confirmado"), sellerId: 4);
        var cancelled = await service.Register(Request("cancelado"), sellerId: 4);

        var sales = await service.ListConfirmed();

        Assert.NotNull(cancelled.Order);
        Assert.NotNull(cancelled.Order.CancelledAt);
        var sale = Assert.Single(sales);
        Assert.Equal(confirmed.Order!.Id, sale.Id);
        Assert.Equal("confirmado", sale.Status);
    }

    [Fact]
    public void Seller_is_allowed()
    {
        var authorize = typeof(OrdersController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .Cast<AuthorizeAttribute>()
            .Single();

        Assert.Null(authorize.Policy);
    }

    private static OrderRequest Request(string status)
    {
        return new OrderRequest
        {
            CustomerId = 1,
            PaymentMethod = "dinheiro",
            Status = status,
            Items = [new OrderItemRequest { ProductId = 2, Quantity = 1m }]
        };
    }

    private static async Task<(OrderService Service, AppDbContext Db)> CreateService()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        db.Roles.Add(new Role { Id = 4, Code = "vendedor", Name = "Vendedor" });
        db.Users.Add(new User
        {
            Id = 4,
            Name = "Ana",
            Email = "ana@salgados.com",
            PasswordHash = "hash",
            RoleId = 4,
            IsActive = true
        });
        db.Customers.Add(new Customer
        {
            Id = 1,
            Name = "Mercado Silva",
            Segment = "atacado",
            CreatedById = 4,
            IsActive = true
        });
        db.Products.AddRange(
            new Product { Id = 1, Name = "Farinha", Kind = "materia_prima", Unit = "kg" },
            new Product { Id = 2, Name = "Coxinha", Kind = "produto_acabado", Unit = "un", CurrentSalePrice = 8.50m },
            new Product { Id = 3, Name = "Pastel", Kind = "produto_acabado", Unit = "un", CurrentSalePrice = 7m });
        db.StockBalances.Add(new StockBalance { ProductId = 2, Quantity = 12m });
        var older = new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
        var newer = new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);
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
                CreatedAt = older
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
                CreatedAt = newer
            });
        await db.SaveChangesAsync();
        return (new OrderService(db, new ReceivableService(db), new StockPostingService(db)), db);
    }
}