using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Contracts.Stock;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Services.Production;

namespace SalgadosTrigo.Api.Services.Stock
{
    public class PurchaseSuggestionService(AppDbContext db, ProductionDayService days)
    {
        public async Task<IReadOnlyList<PurchaseSuggestionResponse>> List(DateOnly date)
        {
            var day = await days.Find(date);
            var needed = day.Products
                .SelectMany(product => product.Materials)
                .GroupBy(material => material.RawMaterialId)
                .ToDictionary(group => group.Key, group => group.Sum(material => material.NeededQuantity));

            var products = await db.Products
                .Where(product => product.Kind == "materia_prima" && product.IsActive)
                .OrderBy(product => product.Name)
                .ToListAsync();
            var productIds = products.Select(product => product.Id).ToArray();
            var balances = await db.StockBalances
                .Where(balance => productIds.Contains(balance.ProductId))
                .ToListAsync();

            var rows = new List<PurchaseSuggestionResponse>();
            foreach (var product in products)
            {
                var stock = balances.SingleOrDefault(balance => balance.ProductId == product.Id)?.Quantity ?? 0m;
                var production = needed.GetValueOrDefault(product.Id);
                var minimum = product.MinimumQuantity ?? 0m;
                var suggested = production + minimum - stock;
                if (suggested <= 0)
                {
                    continue;
                }

                rows.Add(new PurchaseSuggestionResponse
                {
                    ProductId = product.Id,
                    Name = product.Name,
                    StockQuantity = stock,
                    NeededForProduction = production,
                    MinimumQuantity = product.MinimumQuantity,
                    SuggestedQuantity = decimal.Round(suggested, 3, MidpointRounding.AwayFromZero)
                });
            }

            return rows;
        }
    }
}
