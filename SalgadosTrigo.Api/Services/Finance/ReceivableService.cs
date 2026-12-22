using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Finance;
using SalgadosTrigo.Api.Entities.Sales;
using SalgadosTrigo.Api.Contracts.Finance;

namespace SalgadosTrigo.Api.Services.Finance
{
    public class ReceivableService(AppDbContext db)
    {
        public async Task<PaymentTermRule?> FindRule(decimal amount)
        {
            var rules = await db.PaymentTermRules
                .Where(rule => rule.IsActive)
                .OrderBy(rule => rule.SortOrder)
                .ToListAsync();

            return rules.FirstOrDefault(rule =>
                rule.MinAmount <= amount
                && (rule.MaxAmount is null || amount <= rule.MaxAmount));
        }

        public async Task<DueDateResponse?> Preview(DueDateRequest request)
        {
            if (request.Amount < 0)
            {
                return null;
            }

            var rule = await FindRule(request.Amount);
            if (rule is null)
            {
                return null;
            }

            var now = DateTimeOffset.UtcNow;
            return new DueDateResponse
            {
                Amount = request.Amount,
                RuleId = rule.Id,
                Days = rule.Days,
                DueDate = DateOnly.FromDateTime(now.UtcDateTime).AddDays(rule.Days)
            };
        }

        public static string DisplayStatus(Receivable receivable, DateOnly today)
        {
            if (receivable.Status == "aberto" && receivable.DueDate < today)
            {
                return "vencido";
            }

            return receivable.Status;
        }

        public Receivable Open(Order order, PaymentTermRule rule, DateTimeOffset now)
        {
            return new Receivable
            {
                OrderId = order.Id,
                CustomerId = order.CustomerId,
                RuleId = rule.Id,
                Amount = order.TotalAmount,
                DaysApplied = rule.Days,
                DueDate = DateOnly.FromDateTime(now.UtcDateTime).AddDays(rule.Days),
                Status = "aberto",
                CreatedAt = now
            };
        }
    }
}