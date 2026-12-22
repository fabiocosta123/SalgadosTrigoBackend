using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Contracts.Finance;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Finance;

namespace SalgadosTrigo.Api.Services.Finance
{
    public class PaymentTermRuleService(AppDbContext db)
    {
        public async Task<IReadOnlyList<PaymentTermRuleResponse>> List()
        {
            var rules = await db.PaymentTermRules
                .OrderBy(rule => rule.SortOrder)
                .ThenBy(rule => rule.Id)
                .ToListAsync();

            return rules.Select(ToResponse).ToList();
        }

        public async Task<PaymentTermRuleUpdate> Update(long id, PaymentTermRuleRequest request)
        {
            if (request.MinAmount < 0)
            {
                return PaymentTermRuleUpdate.Rejected("Informe o valor mínimo da faixa.");
            }

            if (request.MaxAmount is not null && request.MaxAmount < request.MinAmount)
            {
                return PaymentTermRuleUpdate.Rejected("O valor máximo não pode ser menor que o mínimo.");
            }

            if (request.Days <= 0)
            {
                return PaymentTermRuleUpdate.Rejected("Informe os dias da faixa.");
            }

            if (request.SortOrder <= 0)
            {
                return PaymentTermRuleUpdate.Rejected("Informe a ordem da faixa.");
            }

            var rule = await db.PaymentTermRules.SingleOrDefaultAsync(item => item.Id == id);
            if (rule is null)
            {
                return PaymentTermRuleUpdate.Rejected("Faixa não encontrada.");
            }

            rule.MinAmount = request.MinAmount;
            rule.MaxAmount = request.MaxAmount;
            rule.Days = request.Days;
            rule.IsActive = request.IsActive;
            rule.SortOrder = request.SortOrder;
            await db.SaveChangesAsync();

            return PaymentTermRuleUpdate.Saved(ToResponse(rule));
        }

        private static PaymentTermRuleResponse ToResponse(PaymentTermRule rule)
        {
            return new PaymentTermRuleResponse
            {
                Id = rule.Id,
                MinAmount = rule.MinAmount,
                MaxAmount = rule.MaxAmount,
                Days = rule.Days,
                IsActive = rule.IsActive,
                SortOrder = rule.SortOrder
            };
        }
    }

    public class PaymentTermRuleUpdate
    {
        public PaymentTermRuleResponse? Rule { get; init; }

        public string? Error { get; init; }

        public static PaymentTermRuleUpdate Saved(PaymentTermRuleResponse rule)
        {
            return new PaymentTermRuleUpdate { Rule = rule };
        }

        public static PaymentTermRuleUpdate Rejected(string error)
        {
            return new PaymentTermRuleUpdate { Error = error };
        }
    }
}