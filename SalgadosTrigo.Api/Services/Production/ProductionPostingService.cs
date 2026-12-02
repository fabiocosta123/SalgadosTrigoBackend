using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Contracts.Production;
using SalgadosTrigo.Api.Contracts.Stock;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Services.Stock;

namespace SalgadosTrigo.Api.Services.Production
{
    public class ProductionPostingService(AppDbContext db, StockPostingService stock)
    {
        public async Task<ProductionPostingResult> Post(ProductionPosting posting)
        {
            if (posting.Quantity <= 0)
            {
                return ProductionPostingResult.Rejected("Informe a quantidade produzida.");
            }

            if (posting.Consumption is null || posting.Consumption.Count == 0)
            {
                return ProductionPostingResult.Rejected("Informe ao menos uma matéria-prima.");
            }

            var creatorExists = await db.Users.AnyAsync(user => user.Id == posting.CreatedById && user.IsActive);
            if (!creatorExists)
            {
                return ProductionPostingResult.Rejected("Usuário não encontrado.");
            }

            var order = await db.ProductionOrders.SingleOrDefaultAsync(item => item.Id == posting.ProductionOrderId);
            if (order is null)
            {
                return ProductionPostingResult.Rejected("Ordem de produção não encontrada.");
            }

            if (order.FinishedProductId != posting.FinishedProductId)
            {
                return ProductionPostingResult.Rejected("A ordem não corresponde a esse produto acabado.");
            }

            var finished = await db.Products.SingleOrDefaultAsync(product => product.Id == posting.FinishedProductId);
            if (finished is null || finished.Kind != "produto_acabado")
            {
                return ProductionPostingResult.Rejected("A produção só entra produto acabado.");
            }

            var rawIds = posting.Consumption.Select(item => item.RawMaterialId).ToArray();
            if (rawIds.Distinct().Count() != rawIds.Length)
            {
                return ProductionPostingResult.Rejected("A mesma matéria-prima não repete na produção.");
            }

            var materials = await db.Products
                .Where(product => rawIds.Contains(product.Id))
                .ToListAsync();

            foreach (var item in posting.Consumption)
            {
                if (item.Quantity <= 0)
                {
                    return ProductionPostingResult.Rejected("Informe a quantidade do insumo.");
                }

                if (item.UnitCost < 0)
                {
                    return ProductionPostingResult.Rejected("Informe o custo do insumo.");
                }

                var material = materials.SingleOrDefault(product => product.Id == item.RawMaterialId);
                if (material is null)
                {
                    return ProductionPostingResult.Rejected("Matéria-prima não encontrada.");
                }

                if (material.Kind != "materia_prima")
                {
                    return ProductionPostingResult.Rejected("O consumo da produção só aceita matéria-prima.");
                }
            }

            var ownsTransaction = db.Database.CurrentTransaction is null && db.Database.IsRelational();
            await using var transaction = ownsTransaction
                ? await db.Database.BeginTransactionAsync()
                : null;

            foreach (var item in posting.Consumption)
            {
                var consumed = await stock.Post(new StockPosting
                {
                    ProductId = item.RawMaterialId,
                    Direction = "saida",
                    Quantity = item.Quantity,
                    Reason = "producao_consumo",
                    UnitCost = item.UnitCost,
                    ReferenceType = "production_order",
                    ReferenceId = posting.ProductionOrderId,
                    CreatedById = posting.CreatedById
                });

                if (consumed.Error is not null)
                {
                    if (transaction is not null)
                    {
                        await transaction.RollbackAsync();
                    }

                    return ProductionPostingResult.Rejected(consumed.Error);
                }
            }

            var produced = await stock.Post(new StockPosting
            {
                ProductId = posting.FinishedProductId,
                Direction = "entrada",
                Quantity = posting.Quantity,
                Reason = "producao_entrada",
                ReferenceType = "production_order",
                ReferenceId = posting.ProductionOrderId,
                CreatedById = posting.CreatedById
            });

            if (produced.Error is not null)
            {
                if (transaction is not null)
                {
                    await transaction.RollbackAsync();
                }

                return ProductionPostingResult.Rejected(produced.Error);
            }

            if (transaction is not null)
            {
                await transaction.CommitAsync();
            }

            return ProductionPostingResult.Saved();
        }
    }

    public class ProductionPostingResult
    {
        public string? Error { get; init; }

        public static ProductionPostingResult Saved()
        {
            return new ProductionPostingResult();
        }

        public static ProductionPostingResult Rejected(string error)
        {
            return new ProductionPostingResult { Error = error };
        }
    }
}