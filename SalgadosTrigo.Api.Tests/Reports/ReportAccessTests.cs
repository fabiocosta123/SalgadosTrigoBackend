using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;
using SalgadosTrigo.Api.Authorization;
using SalgadosTrigo.Api.Controllers.Reports;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Catalog;
using SalgadosTrigo.Api.Entities.Identity;
using SalgadosTrigo.Api.Entities.Sales;
using SalgadosTrigo.Api.Services.Reports;

namespace SalgadosTrigo.Api.Tests.Reports;

public class ReportAccessTests
{
    private readonly IAuthorizationService _authorization = BuildAuthorization();
    private readonly IModel _model;

    public ReportAccessTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=salgadostrigo_model;Username=model;Password=model")
            .Options;

        using var context = new AppDbContext(options);
        _model = context.GetService<IDesignTimeModel>().Model;
    }

    [Fact]
    public async Task Seller_is_refused_on_the_commercial_reports()
    {
        var seller = UserWithRole("vendedor");

        Assert.False((await _authorization.AuthorizeAsync(seller, RolePolicies.Finance)).Succeeded);
        Assert.Equal(RolePolicies.Finance, ControllerPolicy());
    }

    [Fact]
    public async Task Administrator_and_finance_receive_the_report_results()
    {
        Assert.True((await _authorization.AuthorizeAsync(UserWithRole("administrador"), RolePolicies.Finance)).Succeeded);
        Assert.True((await _authorization.AuthorizeAsync(UserWithRole("financeiro"), RolePolicies.Finance)).Succeeded);

        var service = await CreateService();
        var customers = await service.TopCustomers();
        var products = await service.TopProducts();
        var spenders = await service.TopSpenders();
        var idle = await service.IdleCustomers(30);

        Assert.Equal(1L, Assert.Single(customers).CustomerId);
        Assert.Equal(2L, Assert.Single(products).ProductId);
        Assert.Equal(40m, Assert.Single(spenders).TotalAmount);
        Assert.Contains(idle, row => row.CustomerId == 2);
    }

    [Fact]
    public void Customer_and_product_queries_use_the_report_indexes()
    {
        Assert.Contains(Index(typeof(Order)), names => names.SequenceEqual(["CustomerId", "OrderedAt"]));
        Assert.Contains(Index(typeof(Order)), names => names.SequenceEqual(["Status", "OrderedAt"]));
        Assert.Contains(Index(typeof(OrderItem)), names => names.SequenceEqual(["ProductId"]));
        Assert.Contains(Index(typeof(Customer)), names => names.SequenceEqual(["Segment", "City"]));

        var tables = _model.GetEntityTypes().Select(entity => entity.GetTableName()).ToArray();
        Assert.DoesNotContain("reports", tables);
    }

    private IEnumerable<string[]> Index(Type entity)
    {
        return _model.FindEntityType(entity)!.GetIndexes()
            .Select(index => index.Properties.Select(property => property.Name).ToArray());
    }

    private static string? ControllerPolicy()
    {
        return typeof(SalesReportsController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .Cast<AuthorizeAttribute>()
            .Single()
            .Policy;
    }

    private static async Task<SalesReportService> CreateService()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        db.Roles.Add(new Role { Id = 4, Code = "vendedor", Name = "Vendedor" });
        db.Users.Add(new User { Id = 4, Name = "Ana", Email = "ana@salgados.com", PasswordHash = "hash", RoleId = 4, IsActive = true });
        db.Customers.AddRange(
            new Customer { Id = 1, Name = "Mercado Silva", Segment = "atacado", City = "Goiânia", CreatedById = 4, IsActive = true },
            new Customer { Id = 2, Name = "Bar Central", Segment = "varejo", City = "Anápolis", CreatedById = 4, IsActive = true });
        db.Products.Add(new Product { Id = 2, Name = "Coxinha", Kind = "produto_acabado", Unit = "un", Category = "salgado", CurrentSalePrice = 8.50m });

        var recent = DateTimeOffset.UtcNow.AddDays(-2);
        db.Orders.AddRange(
            Order(1, 1, "confirmado", recent, 40m),
            Order(2, 1, "rascunho", recent, 100m),
            Order(3, 2, "cancelado", recent, 70m));
        db.OrderItems.AddRange(
            Item(1, 1, 2, 4m),
            Item(2, 2, 2, 100m),
            Item(3, 3, 2, 50m));
        await db.SaveChangesAsync();
        return new SalesReportService(db);
    }

    private static Order Order(long id, long customerId, string status, DateTimeOffset orderedAt, decimal total)
    {
        return new Order
        {
            Id = id,
            CustomerId = customerId,
            SellerId = 4,
            Segment = customerId == 1 ? "atacado" : "varejo",
            PaymentMethod = "dinheiro",
            Status = status,
            OrderedAt = orderedAt,
            Subtotal = total,
            DiscountAmount = 0m,
            TotalAmount = total,
            CancelledAt = status == "cancelado" ? orderedAt : null,
            CreatedAt = orderedAt
        };
    }

    private static OrderItem Item(long id, long orderId, long productId, decimal quantity)
    {
        return new OrderItem
        {
            Id = id,
            OrderId = orderId,
            ProductId = productId,
            Quantity = quantity,
            UnitPrice = 1m,
            LineTotal = quantity
        };
    }

    private static ClaimsPrincipal UserWithRole(string roleCode)
    {
        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.Role, roleCode)],
            authenticationType: "test");

        return new ClaimsPrincipal(identity);
    }

    private static IAuthorizationService BuildAuthorization()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthorization(options => options.AddRolePolicies());

        return services.BuildServiceProvider().GetRequiredService<IAuthorizationService>();
    }
}
