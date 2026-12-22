using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Contracts.Production;
using SalgadosTrigo.Api.Entities.Production;

namespace SalgadosTrigo.Api.Services.Production
{
    public class ProductionOrderService(AppDbContext db, ProductionPostingService posting)
    {
        public async Task<ProductionOrderRegistration> Register(ProductionOrderRequest request, long createdById) 
        {
            if (request.Quantity <= 0)
            {
                return ProductionOrderRegistration.Rejected("Informe a quantidade produzida.");
            }

            var creatorExists = await db.Users.AnyAsync(user => user.Id == createdById && user.IsActive);
            if (!creatorExists)
            {
                return ProductionOrderRegistration.Rejected("Usuário não encontrado.");
            }

            var finished = await db.Products.SingleOrDefaultAsync(product => product.Id == request.FinishedProductId && product.IsActive);
            if (finished is null)
            {
                return ProductionOrderRegistration.Rejected("Produto acabado não encontrado.");
            }

            if (finished.Kind != "produto_acabado")
            {
                return ProductionOrderRegistration.Rejected("A produção deve ser de um produto acabado.");
            }

            var recipe = await db.Recipes.SingleOrDefaultAsync(item => item.FinishedProductId == request.FinishedProductId);
            if (recipe is null)
            {
                return ProductionOrderRegistration.Rejected("Não existe receita cadastrada para o produto acabado informado.");
            }

            var items = await db.RecipeItems
                .Where(item => item.RecipeId == recipe.Id)
                .OrderBy(item => item.Id)
                .ToListAsync();
            if (items.Count == 0)
            {
                return ProductionOrderRegistration.Rejected("Informe ao menos uma matéria-prima.");
            }
            var parameter = await db.Parameters.SingleOrDefaultAsync(item => item.Key == "perda_producao_percent");
            if (parameter is null
                || !decimal.TryParse(parameter.Value, NumberStyles.Number, CultureInfo.InvariantCulture, out var expectedLoss)
                || expectedLoss < 0)
            {
                return ProductionOrderRegistration.Rejected("Informe o percentual de perda.");
            }
            var rawIds = items.Select(item => item.RawMaterialId).ToArray();
            var movements = await db.StockMovements
                .Where(movement => rawIds.Contains(movement.ProductId) && movement.UnitCost != null)
                .ToListAsync();
            var lines = new List<(long RawMaterialId, decimal QuantityConsumed, decimal? UnitCost)>();
            foreach (var item in items)
            {
                var quantityConsumed = decimal.Round(
                    item.Quantity * request.Quantity / recipe.YieldQuantity,
                    3,
                    MidpointRounding.AwayFromZero);
                if (quantityConsumed <= 0)
                {
                    return ProductionOrderRegistration.Rejected("Informe a quantidade do insumo.");
                }
                var unitCost = movements
                    .Where(movement => movement.ProductId == item.RawMaterialId)
                    .OrderByDescending(movement => movement.CreatedAt)
                    .ThenByDescending(movement => movement.Id)
                    .Select(movement => movement.UnitCost)
                    .FirstOrDefault();
                lines.Add((item.RawMaterialId, quantityConsumed, unitCost));
            }
            var ownsTransaction = db.Database.IsRelational();
            await using var transaction = ownsTransaction
                ? await db.Database.BeginTransactionAsync()
                : null;
            var order = new ProductionOrder
            {
                FinishedProductId = request.FinishedProductId,
                QuantityProduced = request.Quantity,
                ExpectedLossPercent = expectedLoss,
                CreatedById = createdById,
                CreatedAt = DateTimeOffset.UtcNow
            };
            db.ProductionOrders.Add(order);
            await db.SaveChangesAsync();
            foreach (var line in lines)
            {
                db.ProductionConsumptions.Add(new ProductionConsumption
                {
                    ProductionOrderId = order.Id,
                    RawMaterialId = line.RawMaterialId,
                    QuantityConsumed = line.QuantityConsumed,
                    UnitCost = line.UnitCost
                });
            }
            await db.SaveChangesAsync();
            var posted = await posting.Post(new ProductionPosting
            {
                ProductionOrderId = order.Id,
                FinishedProductId = request.FinishedProductId,
                Quantity = request.Quantity,
                CreatedById = createdById,
                Consumption = lines.Select(line => new ProductionConsumptionPosting
                {
                    RawMaterialId = line.RawMaterialId,
                    Quantity = line.QuantityConsumed,
                    UnitCost = line.UnitCost
                }).ToList()
            });
            if (posted.Error is not null)
            {
                if (transaction is not null)
                {
                    await transaction.RollbackAsync();
                }
                return ProductionOrderRegistration.Rejected(posted.Error);
            }
            if (transaction is not null)
            {
                await transaction.CommitAsync();
            }
            return ProductionOrderRegistration.Saved(await ToResponse(order));
        }
        public async Task<ProductionOrderRegistration> RecordActualLoss(long orderId, decimal actualLossQuantity)
        {
            if (actualLossQuantity < 0)
            {
                return ProductionOrderRegistration.Rejected("Informe a perda real.");
            }

            var order = await db.ProductionOrders.SingleOrDefaultAsync(item => item.Id == orderId);
            if (order is null)
            {
                return ProductionOrderRegistration.Rejected("Produção não encontrada.");
            }

            order.ActualLossQuantity = actualLossQuantity;
            await db.SaveChangesAsync();
            return ProductionOrderRegistration.Saved(await ToResponse(order));
        }

        private async Task<ProductionOrderResponse> ToResponse(ProductionOrder order)
        {
            var consumptions = await db.ProductionConsumptions
                .Where(item => item.ProductionOrderId == order.Id)
                .OrderBy(item => item.Id)
                .ToListAsync();
            return new ProductionOrderResponse
            {
                Id = order.Id,
                FinishedProductId = order.FinishedProductId,
                QuantityProduced = order.QuantityProduced,
                ExpectedLossPercent = order.ExpectedLossPercent,
                ActualLossQuantity = order.ActualLossQuantity,
                CreatedById = order.CreatedById,
                CreatedAt = order.CreatedAt,
                Consumptions = consumptions.Select(item => new ProductionConsumptionResponse
                {
                    Id = item.Id,
                    RawMaterialId = item.RawMaterialId,
                    QuantityConsumed = item.QuantityConsumed,
                    UnitCost = item.UnitCost
                }).ToList()
            };
        }
    }

    public class ProductionOrderRegistration
    {
        public ProductionOrderResponse? Order { get; init; }

        public string? Error { get; init; }

        public static ProductionOrderRegistration Saved(ProductionOrderResponse order)
        {
            return new ProductionOrderRegistration { Order = order };
        }

        public static ProductionOrderRegistration Rejected(string error)
        {
            return new ProductionOrderRegistration { Error = error };
        }
    }
}