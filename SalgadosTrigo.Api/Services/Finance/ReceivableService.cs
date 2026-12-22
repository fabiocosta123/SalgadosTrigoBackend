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

        public async Task<IReadOnlyList<ReceivableResponse>> List(DateOnly today)
        {
            var rows = await (
                from receivable in db.Receivables
                join customer in db.Customers on receivable.CustomerId equals customer.Id
                orderby receivable.DueDate, receivable.Id
                select new { receivable, customer.Name }).ToListAsync();

            return rows.Select(row => new ReceivableResponse
            {
                Id = row.receivable.Id,
                OrderId = row.receivable.OrderId,
                CustomerId = row.receivable.CustomerId,
                CustomerName = row.Name,
                Amount = row.receivable.Amount,
                DueDate = row.receivable.DueDate,
                DaysApplied = row.receivable.DaysApplied,
                Status = DisplayStatus(row.receivable, today),
                PaidAt = row.receivable.PaidAt,
                PaidAmount = row.receivable.PaidAmount
            }).ToList();
        }

        public async Task<string> Export(DateOnly today)
        {
            var rows = await List(today);
            var lines = new List<string> { "Id;Cliente;Valor;Prazo;Vencimento;Situacao" };
            lines.AddRange(rows.Select(row =>
                $"{row.Id};{row.CustomerName};{row.Amount.ToString(System.Globalization.CultureInfo.InvariantCulture)};{row.DaysApplied};{row.DueDate:yyyy-MM-dd};{row.Status}"));
            return string.Join('\n', lines);
        }

        public async Task<ReceivablePaymentResult> Pay(long id, ReceivablePaymentRequest request)
        {
            if (request.PaidAmount <= 0)
            {
                return ReceivablePaymentResult.Rejected("Informe o valor pago.");
            }

            if (request.PaidAt == default)
            {
                return ReceivablePaymentResult.Rejected("Informe a data do pagamento.");
            }

            var receivable = await db.Receivables.SingleOrDefaultAsync(item => item.Id == id);
            if (receivable is null)
            {
                return ReceivablePaymentResult.Rejected("Boleto não encontrado.");
            }

            if (receivable.Status == "pago")
            {
                return ReceivablePaymentResult.Rejected("O boleto já está pago.");
            }

            if (receivable.Status != "aberto")
            {
                return ReceivablePaymentResult.Rejected("Só o boleto aberto pode ser pago.");
            }

            receivable.PaidAt = request.PaidAt;
            receivable.PaidAmount = request.PaidAmount;
            receivable.Status = "pago";
            await db.SaveChangesAsync();

            var customer = await db.Customers.SingleAsync(item => item.Id == receivable.CustomerId);
            return ReceivablePaymentResult.Saved(new ReceivableResponse
            {
                Id = receivable.Id,
                OrderId = receivable.OrderId,
                CustomerId = receivable.CustomerId,
                CustomerName = customer.Name,
                Amount = receivable.Amount,
                DueDate = receivable.DueDate,
                DaysApplied = receivable.DaysApplied,
                Status = receivable.Status,
                PaidAt = receivable.PaidAt,
                PaidAmount = receivable.PaidAmount
            });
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

    public class ReceivablePaymentResult
    {
        public ReceivableResponse? Receivable { get; init; }

        public string? Error { get; init; }

        public static ReceivablePaymentResult Saved(ReceivableResponse receivable)
        {
            return new ReceivablePaymentResult { Receivable = receivable };
        }

        public static ReceivablePaymentResult Rejected(string error)
        {
            return new ReceivablePaymentResult { Error = error };
        }
    }
}