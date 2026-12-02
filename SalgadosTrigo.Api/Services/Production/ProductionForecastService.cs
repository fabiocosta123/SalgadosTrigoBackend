using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Contracts.Production;

namespace SalgadosTrigo.Api.Services.Production
{
    public class ProductionForecastService(AppDbContext db)
    {
        public const string NotFoundMessage = "Produto acabado não encontrado.";
        
        public async Task<ProductionForecastQuery> Find(long finishedProductId)
        {
            var finished = await db.Products.SingleOrDefaultAsync(product => product.Id == finishedProductId && product.IsActive); 
            if (finished is null)
            {
                return ProductionForecastQuery.Rejected(NotFoundMessage);
            }

            if (finished.Kind != "produto_acabado")
            {
                return ProductionForecastQuery.Rejected("A previsão é só produto acabado.");

            }

            var recipe = await db.Recipes.SingleOrDefaultAsync(item => item.FinishedProductId == finishedProductId);

            if (recipe is null)
            {
                return ProductionForecastQuery.Rejected("Não existe receita cadastrada para o produto.");
            }

            var items = await db.RecipeItems
                .Where(item => item.RecipeId == recipe.Id)
                .ToListAsync();

            if (items.Count == 0)
            {
                return ProductionForecastQuery.Rejected("Informe ao menos uma matéria prima.");
            }

            var parameter = await db.Parameters.SingleOrDefaultAsync(item => item.Key == "perda_producao_percent");
            if (parameter is null
                || !decimal.TryParse(parameter.Value, NumberStyles.Number, CultureInfo.InvariantCulture, out var expectedLoss)
                || expectedLoss < 0
                || expectedLoss > 100)
            {
                return ProductionForecastQuery.Rejected("Informe o percentual de perda.");
            }

            var rawIds = items.Select(item => item.RawMaterialId).ToArray();
            var balances = await db.StockBalances
                .Where(balance => rawIds.Contains(balance.ProductId))
                .ToListAsync();

            var capacity = decimal.MaxValue;
            foreach (var item in items)
            {
                if (item.Quantity <= 0)
                {
                    return ProductionForecastQuery.Rejected("Informe a quantidade do insumo.");
                }
                var stock = balances.SingleOrDefault(balance => balance.ProductId == item.RawMaterialId)?.Quantity ?? 0m;
                var units = stock * recipe.YieldQuantity / item.Quantity;
                if (units < capacity)
                {
                    capacity = units;
                }
            }
            var quantity = decimal.Round(capacity * (100m - expectedLoss) / 100m, 3, MidpointRounding.AwayFromZero);
            return ProductionForecastQuery.Found(new ProductionForecastResponse
            {
                FinishedProductId = finishedProductId,
                Quantity = quantity,
                ExpectedLossPercent = expectedLoss
            });
        }
    }

    public class ProductionForecastQuery
    {
        public ProductionForecastResponse? Forecast { get; init; }
        public string? Error { get; init; }
        public static ProductionForecastQuery Found(ProductionForecastResponse forecast)
        {
            return new ProductionForecastQuery { Forecast = forecast };
        }
        public static ProductionForecastQuery Rejected(string error)
        {
            return new ProductionForecastQuery { Error = error };
        }
    }
}