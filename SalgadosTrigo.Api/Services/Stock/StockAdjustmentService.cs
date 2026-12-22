using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Contracts.Stock;
using SalgadosTrigo.Api.Data;

namespace SalgadosTrigo.Api.Services.Stock
{
    public class StockAdjustmentService(AppDbContext db, StockPostingService stock)
    {
        public async Task<StockAdjustmentRegistration> Register(StockAdjustmentRequest request, long createdById)
        {
            var posted = await stock.Post(new StockPosting
            {
                ProductId = request.ProductId,
                Direction = request.Direction,
                Quantity = request.Quantity,
                Reason = "ajuste",
                UnitCost = request.UnitCost,
                Notes = request.Notes,
                CreatedById = createdById
            });

            if (posted.Error is not null || posted.MovementId is null || posted.BalanceAfter is null)
            {
                return StockAdjustmentRegistration.Rejected(posted.Error ?? "Não foi possível lançar o ajuste.");
            }

            var balance = await db.StockBalances.SingleAsync(item => item.ProductId == request.ProductId);
            return StockAdjustmentRegistration.Saved(new StockAdjustmentResponse
            {
                MovementId = posted.MovementId.Value,
                ProductId = request.ProductId,
                Direction = request.Direction.Trim(),
                Quantity = request.Quantity,
                BalanceAfter = posted.BalanceAfter.Value,
                AverageCost = balance.AverageCost
            });
        }
    }

    public class StockAdjustmentRegistration
    {
        public StockAdjustmentResponse? Adjustment { get; init; }

        public string? Error { get; init; }

        public static StockAdjustmentRegistration Saved(StockAdjustmentResponse adjustment)
        {
            return new StockAdjustmentRegistration { Adjustment = adjustment };
        }

        public static StockAdjustmentRegistration Rejected(string error)
        {
            return new StockAdjustmentRegistration { Error = error };
        }
    }
}
