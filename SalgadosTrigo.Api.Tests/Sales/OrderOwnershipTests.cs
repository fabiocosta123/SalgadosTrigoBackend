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

public class OrderOwnershipTests
{
    [Fact]
    public async Task Seller_confirms_own_order()
    {
        var (service, _) = await CreateService();
        var draft = await service.Register(Request(), sellerId: 4);

        var confirmed = await service.Confirm(draft.Order!.Id, userId: 4, roleCode: "vendedor");

        Assert.NotNull(confirmed.Order);
        Assert.False(confirmed.IsForbidden);
        Assert.Equal("confirmado", confirmed.Order.Status);
        Assert.Equal(4L, confirmed.Order.SellerId);
    }

    [Fact]
    public async Task Seller_cannot_confirm_or_cancel_another_sellers_order()
    {
        var (service, db) = await CreateService();
        var draft = await service.Register(Request(), sellerId: 5);

        var confirmed = await service.Confirm(draft.Order!.Id, userId: 4, roleCode: "vendedor");
        var cancelled = await service.Cancel(draft.Order.Id, userId: 4, roleCode: "vendedor");

        Assert.Null(confirmed.Order);
        Assert.True(confirmed.IsForbidden);
        Assert.Equal(OrderService.OtherSellerMessage, confirmed.Error);
        Assert.Null(cancelled.Order);
        Assert.True(cancelled.IsForbidden);
        Assert.Equal(OrderService.OtherSellerMessage, cancelled.Error);
        Assert.Equal("rascunho", (await db.Orders.SingleAsync(order => order.Id == draft.Order.Id)).Status);
    }

    [Fact]
    public async Task Factory_role_confirms_and_cancels_any_order()
    {
        var (service, _) = await CreateService();
        var draft = await service.Register(Request(), sellerId: 4);

        var confirmed = await service.Confirm(draft.Order!.Id, userId: 2, roleCode: "gerente");
        var cancelled = await service.Cancel(draft.Order.Id, userId: 2, roleCode: "gerente");

        Assert.Equal("confirmado", confirmed.Order!.Status);
        Assert.Equal("cancelado", cancelled.Order!.Status);
        Assert.Equal(4L, cancelled.Order.SellerId);
    }

    private static OrderRequest Request()
    {
        return new OrderRequest
        {
            CustomerId = 1,
            PaymentMethod = "dinheiro",
            Status = "rascunho",
            Items = [new OrderItemRequest { ProductId = 2, Quantity = 1m }]
        };
    }

    private static async Task<(OrderService Service, AppDbContext Db)> CreateService()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        db.Roles.AddRange(
            new Role { Id = 2, Code = "gerente", Name = "Gerente" },
            new Role { Id = 4, Code = "vendedor", Name = "Vendedor" });
        db.Users.AddRange(
            new User { Id = 2, Name = "Bia", Email = "bia@salgados.com", PasswordHash = "hash", RoleId = 2, IsActive = true },
            new User { Id = 4, Name = "Ana", Email = "ana@salgados.com", PasswordHash = "hash", RoleId = 4, IsActive = true },
            new User { Id = 5, Name = "Bruno", Email = "bruno@salgados.com", PasswordHash = "hash", RoleId = 4, IsActive = true });
        db.Customers.Add(new Customer { Id = 1, Name = "Mercado Silva", Segment = "atacado", CreatedById = 4, IsActive = true });
        db.Products.Add(new Product { Id = 2, Name = "Coxinha", Kind = "produto_acabado", Unit = "un", CurrentSalePrice = 8.50m });
        db.StockBalances.Add(new StockBalance { ProductId = 2, Quantity = 10m });
        await db.SaveChangesAsync();
        return (new OrderService(db, new ReceivableService(db), new StockPostingService(db)), db);
    }
}
