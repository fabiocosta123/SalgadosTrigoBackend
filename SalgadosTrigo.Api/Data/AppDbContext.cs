using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Entities.Catalog;
using SalgadosTrigo.Api.Entities.Identity;
using SalgadosTrigo.Api.Entities.Stock;
using SalgadosTrigo.Api.Entities.Production;
using SalgadosTrigo.Api.Entities.Sales;
using SalgadosTrigo.Api.Entities.Finance;

namespace SalgadosTrigo.Api.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {

        }

        public DbSet<Role> Roles => Set<Role>();
        public DbSet<User> Users => Set<User>();
        public DbSet<Customer> Customers => Set<Customer>();
        public DbSet<Supplier> Suppliers => Set<Supplier>();
        public DbSet<Product> Products => Set<Product>();
        public DbSet<Recipe> Recipes => Set<Recipe>();
        public DbSet<RecipeItem> RecipeItems => Set<RecipeItem>();
        public DbSet<StockBalance> StockBalances => Set<StockBalance>();
        public DbSet<StockMovement> StockMovements => Set<StockMovement>();
        public DbSet<PurchaseEntry> PurchaseEntries => Set<PurchaseEntry>();
        public DbSet<PurchaseEntryItem> PurchaseEntryItems => Set<PurchaseEntryItem>();
        public DbSet<Parameter> Parameters => Set<Parameter>();
        public DbSet<ProductionOrder> ProductionOrders => Set<ProductionOrder>();
        public DbSet<ProductionConsumption> ProductionConsumptions => Set<ProductionConsumption>();
        public DbSet<Order> Orders => Set<Order>();
        public DbSet<OrderItem> OrderItems => Set<OrderItem>();
        public DbSet<PaymentTermRule> PaymentTermRules => Set<PaymentTermRule>();
        public DbSet<Receivable> Receivables => Set<Receivable>();
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        }
    }
}
