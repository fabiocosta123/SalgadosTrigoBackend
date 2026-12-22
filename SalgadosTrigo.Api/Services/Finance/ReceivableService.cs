using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Finance;
using SalgadosTrigo.Api.Entities.Sales;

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