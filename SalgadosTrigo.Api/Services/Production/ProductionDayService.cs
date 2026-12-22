using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Contracts.Production;
using SalgadosTrigo.Api.Data;

namespace SalgadosTrigo.Api.Services.Production
{
    public class ProductionDayService(AppDbContext db)
    {
        public async Task<ProductionDayResponse> Find(DateOnly date)
        {
            var orders = await db.Orders
                .Where(order => order.Status == "confirmado" && order.ScheduledProductionDate == date)
                .ToListAsync();
            var orderIds = orders.Select(order => order.Id).ToArray();
            var items = await db.OrderItems
                .Where(item => orderIds.Contains(item.OrderId))
                .ToListAsync();
            var movements = await db.StockMovements
                .Where(movement =>
                    movement.ReferenceType == "order"
                    && movement.ReferenceId != null
                    && orderIds.Contains(movement.ReferenceId.Value)
                    && movement.Reason == "venda")
                .ToListAsync();

            var productIds = items.Select(item => item.ProductId).Distinct().ToArray();
            var products = await db.Products.Where(product => productIds.Contains(product.Id)).ToListAsync();
            var recipes = await db.Recipes.Where(recipe => productIds.Contains(recipe.FinishedProductId)).ToListAsync();
            var recipeIds = recipes.Select(recipe => recipe.Id).ToArray();
            var recipeItems = await db.RecipeItems.Where(item => recipeIds.Contains(item.RecipeId)).ToListAsync();
            var rawIds = recipeItems.Select(item => item.RawMaterialId).Distinct().ToArray();
            var rawProducts = await db.Products.Where(product => rawIds.Contains(product.Id)).ToListAsync();
            var balances = await db.StockBalances.Where(balance => rawIds.Contains(balance.ProductId)).ToListAsync();
            var loss = await ReadLoss();

            var rows = new List<ProductionDayProductResponse>();
            foreach (var productId in productIds.OrderBy(id => products.Single(product => product.Id == id).Name))
            {
                var product = products.Single(item => item.Id == productId);
                var ordered = items.Where(item => item.ProductId == productId).Sum(item => item.Quantity);
                var shipped = movements
                    .Where(movement => movement.ProductId == productId && movement.Direction == "saida")
                    .Sum(movement => movement.Quantity);
                var returned = movements
                    .Where(movement => movement.ProductId == productId && movement.Direction == "entrada")
                    .Sum(movement => movement.Quantity);
                var ready = shipped - returned;
                if (ready < 0)
                {
                    ready = 0;
                }

                var toProduce = ordered - ready;
                if (toProduce < 0)
                {
                    toProduce = 0;
                }

                rows.Add(new ProductionDayProductResponse
                {
                    ProductId = product.Id,
                    Name = product.Name,
                    OrderedQuantity = ordered,
                    ReadyQuantity = ready,
                    ToProduceQuantity = toProduce,
                    Materials = Materials(productId, toProduce, loss, recipes, recipeItems, rawProducts, balances)
                });
            }

            return new ProductionDayResponse
            {
                Date = date,
                Products = rows
            };
        }

        private static List<ProductionDayMaterialResponse> Materials(
            long productId,
            decimal toProduce,
            decimal loss,
            List<Entities.Catalog.Recipe> recipes,
            List<Entities.Catalog.RecipeItem> recipeItems,
            List<Entities.Catalog.Product> rawProducts,
            List<Entities.Stock.StockBalance> balances)
        {
            var recipe = recipes.SingleOrDefault(item => item.FinishedProductId == productId);
            if (recipe is null || toProduce <= 0 || recipe.YieldQuantity <= 0)
            {
                return [];
            }

            var gross = loss >= 100
                ? toProduce
                : decimal.Round(toProduce * 100m / (100m - loss), 3, MidpointRounding.AwayFromZero);

            return recipeItems
                .Where(item => item.RecipeId == recipe.Id)
                .Select(item =>
                {
                    var needed = decimal.Round(item.Quantity * gross / recipe.YieldQuantity, 3, MidpointRounding.AwayFromZero);
                    var stock = balances.SingleOrDefault(balance => balance.ProductId == item.RawMaterialId)?.Quantity ?? 0m;
                    var shortage = needed > stock ? needed - stock : 0m;
                    var raw = rawProducts.Single(product => product.Id == item.RawMaterialId);
                    return new ProductionDayMaterialResponse
                    {
                        RawMaterialId = raw.Id,
                        Name = raw.Name,
                        NeededQuantity = needed,
                        StockQuantity = stock,
                        ShortageQuantity = shortage
                    };
                })
                .ToList();
        }

        private async Task<decimal> ReadLoss()
        {
            var parameter = await db.Parameters.SingleOrDefaultAsync(item => item.Key == "perda_producao_percent");
            if (parameter is null
                || !decimal.TryParse(parameter.Value, NumberStyles.Number, CultureInfo.InvariantCulture, out var loss)
                || loss < 0)
            {
                return 0m;
            }

            return loss;
        }
    }
}
