using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Contracts.Sales;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Catalog;
using SalgadosTrigo.Api.Entities.Identity;
using SalgadosTrigo.Api.Entities.Stock;
using SalgadosTrigo.Api.Services.Finance;
using SalgadosTrigo.Api.Services.Sales;
using SalgadosTrigo.Api.Services.Stock;

namespace SalgadosTrigo.Api.Tests.Sales;

public class OrderStockTests
{
    [Fact]
    public async Task Confirming_120_with_balance_45_ships_45_and_leaves_75_to_produce()
    {
        var (service, db) = await CreateService(45m);

        var result = await service.Register(Request("confirmado", 120m), sellerId: 4);

        Assert.NotNull(result.Order);
        var movement = Assert.Single(await db.StockMovements.Where(row => row.ReferenceType == "order").ToListAsync());
        Assert.Equal("saida", movement.Direction);
        Assert.Equal("venda", movement.Reason);
        Assert.Equal(45m, movement.Quantity);
        Assert.Equal(0m, movement.BalanceAfter);
        Assert.Equal(0m, (await db.StockBalances.SingleAsync(balance => balance.ProductId == 2)).Quantity);
        Assert.Equal(75m, await service.QuantityToProduce(result.Order.Id, 2));
    }

    [Fact]
    public async Task Draft_does_not_post_stock()
    {
        var (service, db) = await CreateService(45m);

        var result = await service.Register(Request("rascunho", 120m), sellerId: 4);

        Assert.NotNull(result.Order);
        Assert.Equal(45m, (await db.StockBalances.SingleAsync(balance => balance.ProductId == 2)).Quantity);
        Assert.Equal(0, await db.StockMovements.CountAsync(movement => movement.ReferenceType == "order"));
    }

    [Fact]
    public async Task Confirming_a_draft_ships_the_ready_quantity()
    {
        var (service, db) = await CreateService(45m);
        var draft = await service.Register(Request("rascunho", 120m), sellerId: 4);

        var confirmed = await service.Confirm(draft.Order!.Id, userId: 4, roleCode: "vendedor");

        Assert.Equal("confirmado", confirmed.Order!.Status);
        Assert.Equal(0m, (await db.StockBalances.SingleAsync(balance => balance.ProductId == 2)).Quantity);
        Assert.Equal(75m, await service.QuantityToProduce(draft.Order.Id, 2));
    }

    [Fact]
    public async Task Raw_material_is_still_refused()
    {
        var (service, db) = await CreateService(45m);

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
        Assert.Equal(45m, (await db.StockBalances.SingleAsync(balance => balance.ProductId == 2)).Quantity);
    }

    private static OrderRequest Request(string status, decimal quantity)
    {
        return new OrderRequest
        {
            CustomerId = 1,
            PaymentMethod = "dinheiro",
            Status = status,
            Items = [new OrderItemRequest { ProductId = 2, Quantity = quantity }]
        };
    }

    private static async Task<(OrderService Service, AppDbContext Db)> CreateService(decimal balance)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        db.Roles.Add(new Role { Id = 4, Code = "vendedor", Name = "Vendedor" });
        db.Users.Add(new User { Id = 4, Name = "Ana", Email = "ana@salgados.com", PasswordHash = "hash", RoleId = 4, IsActive = true });
        db.Customers.Add(new Customer { Id = 1, Name = "Mercado Silva", Segment = "atacado", CreatedById = 4, IsActive = true });
        db.Products.AddRange(
            new Product { Id = 1, Name = "Farinha", Kind = "materia_prima", Unit = "kg" },
            new Product { Id = 2, Name = "Coxinha", Kind = "produto_acabado", Unit = "un", CurrentSalePrice = 8.50m });
        db.StockBalances.Add(new StockBalance { ProductId = 2, Quantity = balance });
        await db.SaveChangesAsync();
        return (new OrderService(db, new ReceivableService(db), new StockPostingService(db)), db);
    }
}
