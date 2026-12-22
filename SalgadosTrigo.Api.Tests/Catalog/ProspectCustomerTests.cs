using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Contracts.Catalog;
using SalgadosTrigo.Api.Contracts.Sales;
using SalgadosTrigo.Api.Controllers.Catalog;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Catalog;
using SalgadosTrigo.Api.Entities.Identity;
using SalgadosTrigo.Api.Services.Catalog;
using SalgadosTrigo.Api.Services.Sales;
using SalgadosTrigo.Api.Services.Finance;

namespace SalgadosTrigo.Api.Tests.Catalog;

public class ProspectCustomerTests
{
    [Fact]
    public async Task Prospect_keeps_name_phone_and_segment_with_empty_document()
    {
        var (customers, _, db) = await CreateServices();

        var result = await customers.RegisterProspect(new ProspectCustomerRequest
        {
            Name = "Bar da Esquina",
            Phone = "11988887777",
            Segment = "varejo"
        }, createdById: 4);

        Assert.NotNull(result.Customer);
        Assert.Equal("Bar da Esquina", result.Customer.Name);
        Assert.Equal("11988887777", result.Customer.Phone);
        Assert.Equal("varejo", result.Customer.Segment);
        Assert.True(result.Customer.IsProspect);
        Assert.True(result.Customer.IsActive);
        Assert.Equal(4L, result.Customer.CreatedById);
        Assert.Null(result.Customer.Document);
        Assert.Null(result.Customer.Street);
        Assert.Null(result.Customer.City);
        Assert.Null(result.Customer.State);

        var stored = await db.Customers.SingleAsync();
        Assert.True(stored.IsProspect);
        Assert.Null(stored.Document);
    }

    [Fact]
    public async Task Prospect_without_phone_is_refused()
    {
        var (customers, _, db) = await CreateServices();

        var result = await customers.RegisterProspect(new ProspectCustomerRequest
        {
            Name = "Bar da Esquina",
            Phone = " ",
            Segment = "varejo"
        }, createdById: 4);

        Assert.Null(result.Customer);
        Assert.Equal("Informe o telefone do cliente.", result.Error);
        Assert.Equal(0, await db.Customers.CountAsync());
    }

    [Fact]
    public async Task Prospect_can_be_the_customer_of_an_order()
    {
        var (customers, orders, _) = await CreateServices();
        var prospect = await customers.RegisterProspect(new ProspectCustomerRequest
        {
            Name = "Bar da Esquina",
            Phone = "11988887777",
            Segment = "varejo"
        }, createdById: 4);

        var order = await orders.Register(new OrderRequest
        {
            CustomerId = prospect.Customer!.Id,
            PaymentMethod = "dinheiro",
            Status = "rascunho",
            Items = [new OrderItemRequest { ProductId = 1, Quantity = 2m }]
        }, sellerId: 4);

        Assert.NotNull(order.Order);
        Assert.Equal(prospect.Customer.Id, order.Order.CustomerId);
        Assert.Equal("varejo", order.Order.Segment);
        Assert.Equal(17m, order.Order.TotalAmount);
    }

    [Fact]
    public void Seller_is_allowed()
    {
        var authorize = typeof(CustomersController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .Cast<AuthorizeAttribute>()
            .Single();

        Assert.Null(authorize.Policy);
    }

    private static async Task<(CustomerService Customers, OrderService Orders, AppDbContext Db)> CreateServices()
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
        db.Products.Add(new Product
        {
            Id = 1,
            Name = "Coxinha",
            Kind = "produto_acabado",
            Unit = "un",
            CurrentSalePrice = 8.50m
        });
        await db.SaveChangesAsync();
        return (new CustomerService(db), new OrderService(db, new ReceivableService(db), new SalgadosTrigo.Api.Services.Stock.StockPostingService(db)), db);
    }
}