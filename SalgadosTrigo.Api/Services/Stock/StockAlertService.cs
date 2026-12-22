using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Contracts.Stock;
using SalgadosTrigo.Api.Data;

namespace SalgadosTrigo.Api.Services.Stock
{
    public class StockAlertService(AppDbContext db)
    {
        public async Task<IReadOnlyList<StockAlertResponse>> List()
        {
            var products = await db.Products
                .Where(product => product.IsActive && product.MinimumQuantity != null)
                .OrderBy(product => product.Name)
                .ToListAsync();
            var productIds = products.Select(product => product.Id).ToArray();
            var balances = await db.StockBalances
                .Where(balance => productIds.Contains(balance.ProductId))
                .ToListAsync();

            return products
                .Select(product =>
                {
                    var quantity = balances.SingleOrDefault(balance => balance.ProductId == product.Id)?.Quantity ?? 0m;
                    return new StockAlertResponse
                    {
                        ProductId = product.Id,
                        Name = product.Name,
                        Kind = product.Kind,
                        Quantity = quantity,
                        MinimumQuantity = product.MinimumQuantity!.Value
                    };
                })
                .Where(row => row.Quantity < row.MinimumQuantity)
                .ToList();
        }
    }
}
