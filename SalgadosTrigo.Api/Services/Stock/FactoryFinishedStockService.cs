using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Contracts.Stock;
using SalgadosTrigo.Api.Data;

namespace SalgadosTrigo.Api.Services.Stock
{
    public class FactoryFinishedStockService(AppDbContext db)
    {
        public async Task<IReadOnlyList<FactoryFinishedStockResponse>> List()
        {
            var products = await db.Products
                .Where(product => product.Kind == "produto_acabado" && product.IsActive)
                .OrderBy(product => product.Name)
                .ToListAsync();
            var productIds = products.Select(product => product.Id).ToArray();
            var balances = await db.StockBalances
                .Where(balance => productIds.Contains(balance.ProductId))
                .ToListAsync();
            var movements = await db.StockMovements
                .Where(movement => productIds.Contains(movement.ProductId) && movement.Reason == "producao_entrada")
                .ToListAsync();

            return products.Select(product =>
            {
                var lastCost = movements
                    .Where(movement => movement.ProductId == product.Id)
                    .OrderByDescending(movement => movement.CreatedAt)
                    .ThenByDescending(movement => movement.Id)
                    .Select(movement => movement.UnitCost)
                    .FirstOrDefault();

                return new FactoryFinishedStockResponse
                {
                    ProductId = product.Id,
                    Name = product.Name,
                    Unit = product.Unit,
                    Quantity = balances.SingleOrDefault(balance => balance.ProductId == product.Id)?.Quantity ?? 0m,
                    LastProductionCost = lastCost
                };
            }).ToList();
        }
    }
}
