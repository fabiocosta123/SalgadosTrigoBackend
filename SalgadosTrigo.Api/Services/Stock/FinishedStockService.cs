using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Contracts.Stock;
using SalgadosTrigo.Api.Data;

namespace SalgadosTrigo.Api.Services.Stock
{
    public class FinishedStockService(AppDbContext db)
    {
        public async Task<IReadOnlyList<FinishedStockResponse>> List()
        {
            var products = await db.Products
                .Where(product => product.Kind == "produto_acabado" && product.IsActive)
                .OrderBy(product => product.Name)
                .ToListAsync();

            var productIds = products.Select(product => product.Id).ToArray();
            var balances = await db.StockBalances
                .Where(balance => productIds.Contains(balance.ProductId))
                .ToListAsync();

            return products.Select(product => new FinishedStockResponse
            {
                ProductId = product.Id,
                Name = product.Name,
                Unit = product.Unit,
                Category = product.Category,
                CurrentSalePrice = product.CurrentSalePrice,
                Quantity = balances.SingleOrDefault(balance => balance.ProductId == product.Id)?.Quantity ?? 0m
            }).ToList();
        }
    }
}