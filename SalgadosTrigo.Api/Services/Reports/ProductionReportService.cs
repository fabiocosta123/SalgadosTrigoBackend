using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Contracts.Reports;
using SalgadosTrigo.Api.Data;

namespace SalgadosTrigo.Api.Services.Reports
{
    public class ProductionReportService(AppDbContext db)
    {
        public async Task<IReadOnlyList<LossReportResponse>> Loss(DateOnly from, DateOnly to)
        {
            var start = new DateTimeOffset(from.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            var end = new DateTimeOffset(to.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);

            return await db.ProductionOrders
                .Where(order => order.CreatedAt >= start && order.CreatedAt < end)
                .OrderBy(order => order.CreatedAt)
                .ThenBy(order => order.Id)
                .Select(order => new LossReportResponse
                {
                    ProductionOrderId = order.Id,
                    FinishedProductId = order.FinishedProductId,
                    QuantityProduced = order.QuantityProduced,
                    ExpectedLossPercent = order.ExpectedLossPercent,
                    ActualLossQuantity = order.ActualLossQuantity,
                    CreatedAt = order.CreatedAt
                })
                .ToListAsync();
        }
    }
}
