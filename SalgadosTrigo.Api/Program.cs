using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Services.Catalog;
using SalgadosTrigo.Api.Services.Identity;
using SalgadosTrigo.Api.Entities.Identity;
using SalgadosTrigo.Api.Authorization;
using SalgadosTrigo.Api.Services.Stock;
using Microsoft.AspNetCore.Authentication.Cookies;
using SalgadosTrigo.Api.Services.Production;
using SalgadosTrigo.Api.Services.Sales;
using SalgadosTrigo.Api.Services.Finance;
using SalgadosTrigo.Api.Services.Reports;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Add services for dependency injection
builder.Services.AddDbContext<AppDbContext>(options =>
options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

// add scoped
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<LoginService>();
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<ProductService>();
builder.Services.AddScoped<CustomerService>();
builder.Services.AddScoped<SupplierService>();
builder.Services.AddScoped<RecipeService>();
builder.Services.AddScoped<StockPostingService>();
builder.Services.AddScoped<PurchaseEntryService>();
builder.Services.AddScoped<StockBalanceService>();
builder.Services.AddScoped<FinishedStockService>();
builder.Services.AddScoped<FactoryFinishedStockService>();
builder.Services.AddScoped<StockAlertService>();
builder.Services.AddScoped<StockAdjustmentService>();
builder.Services.AddScoped<PurchaseSuggestionService>();
builder.Services.AddScoped<ReceivableService>();
builder.Services.AddScoped<PaymentTermRuleService>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<SalesReportService>();
builder.Services.AddScoped<PurchaseReportService>();
builder.Services.AddScoped<ProductionReportService>();
builder.Services.AddScoped<DailyBoardService>();
builder.Services.AddScoped<ProductionPostingService>();
builder.Services.AddScoped<ProductionOrderService>();
builder.Services.AddScoped<ProductionForecastService>();
builder.Services.AddScoped<ProductionDayService>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };

        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });

builder.Services.AddAuthorization(options => options.AddRolePolicies());

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();
