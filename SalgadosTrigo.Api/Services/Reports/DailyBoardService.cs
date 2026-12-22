using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Contracts.Finance;
using SalgadosTrigo.Api.Contracts.Reports;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Services.Finance;
using SalgadosTrigo.Api.Services.Production;
using SalgadosTrigo.Api.Services.Stock;

namespace SalgadosTrigo.Api.Services.Reports
{
    public class DailyBoardService(
        AppDbContext db,
        ProductionDayService production,
        StockAlertService alerts)
    {
        public async Task<DailyBoardResponse> Find(DateOnly date)
        {
            var start = new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            var end = start.AddDays(1);
            var sales = await db.Orders
                .Where(order => order.Status == "confirmado" && order.OrderedAt >= start && order.OrderedAt < end)
                .ToListAsync();

            return new DailyBoardResponse
            {
                Date = date,
                SalesAmount = sales.Sum(order => order.TotalAmount),
                SalesCount = sales.Count,
                OpenOrderCount = await CountOpenOrders(),
                Production = await production.Find(date),
                LowStock = await alerts.List(),
                DueSoon = await Receivables(date, overdue: false),
                Overdue = await Receivables(date, overdue: true)
            };
        }

        private async Task<int> CountOpenOrders()
        {
            var drafts = await db.Orders.CountAsync(order => order.Status == "rascunho");
            var confirmed = await db.Orders
                .Where(order => order.Status == "confirmado")
                .ToListAsync();
            var openConfirmed = 0;
            foreach (var order in confirmed)
            {
                if (await HasQuantityToProduce(order.Id))
                {
                    openConfirmed++;
                }
            }

            return drafts + openConfirmed;
        }

        private async Task<bool> HasQuantityToProduce(long orderId)
        {
            var items = await db.OrderItems.Where(item => item.OrderId == orderId).ToListAsync();
            var movements = await db.StockMovements
                .Where(movement =>
                    movement.ReferenceType == "order"
                    && movement.ReferenceId == orderId
                    && movement.Reason == "venda")
                .ToListAsync();

            foreach (var item in items)
            {
                var shipped = movements
                    .Where(movement => movement.ProductId == item.ProductId && movement.Direction == "saida")
                    .Sum(movement => movement.Quantity);
                var returned = movements
                    .Where(movement => movement.ProductId == item.ProductId && movement.Direction == "entrada")
                    .Sum(movement => movement.Quantity);
                if (item.Quantity - (shipped - returned) > 0)
                {
                    return true;
                }
            }

            return false;
        }

        private async Task<IReadOnlyList<ReceivableResponse>> Receivables(DateOnly today, bool overdue)
        {
            var horizon = today.AddDays(7);
            var rows = await (
                from receivable in db.Receivables
                join customer in db.Customers on receivable.CustomerId equals customer.Id
                where receivable.Status == "aberto"
                orderby receivable.DueDate, receivable.Id
                select new { receivable, customer.Name }).ToListAsync();

            return rows
                .Where(row => overdue
                    ? row.receivable.DueDate < today
                    : row.receivable.DueDate >= today && row.receivable.DueDate <= horizon)
                .Select(row => new ReceivableResponse
                {
                    Id = row.receivable.Id,
                    OrderId = row.receivable.OrderId,
                    CustomerId = row.receivable.CustomerId,
                    CustomerName = row.Name,
                    Amount = row.receivable.Amount,
                    DueDate = row.receivable.DueDate,
                    DaysApplied = row.receivable.DaysApplied,
                    Status = ReceivableService.DisplayStatus(row.receivable, today),
                    PaidAt = row.receivable.PaidAt,
                    PaidAmount = row.receivable.PaidAmount
                })
                .ToList();
        }
    }
}
