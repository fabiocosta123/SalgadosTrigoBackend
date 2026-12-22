using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Contracts.Finance;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Catalog;
using SalgadosTrigo.Api.Entities.Finance;
using SalgadosTrigo.Api.Entities.Identity;
using SalgadosTrigo.Api.Services.Finance;

namespace SalgadosTrigo.Api.Tests.Finance;

public class ReceivablePaymentTests
{
    [Fact]
    public async Task Payment_saves_date_amount_and_paid_status_without_changing_due_date()
    {
        var (service, db) = await CreateService();
        var paidAt = new DateTimeOffset(2026, 12, 22, 15, 0, 0, TimeSpan.Zero);

        var result = await service.Pay(1, new ReceivablePaymentRequest { PaidAt = paidAt, PaidAmount = 200m });

        Assert.NotNull(result.Receivable);
        Assert.Equal("pago", result.Receivable.Status);
        Assert.Equal(paidAt, result.Receivable.PaidAt);
        Assert.Equal(200m, result.Receivable.PaidAmount);
        Assert.Equal(new DateOnly(2026, 12, 29), result.Receivable.DueDate);
        Assert.Equal(new DateOnly(2026, 12, 29), (await db.Receivables.SingleAsync()).DueDate);
    }

    [Fact]
    public async Task Already_paid_receivable_is_refused()
    {
        var (service, _) = await CreateService();
        var paidAt = new DateTimeOffset(2026, 12, 22, 15, 0, 0, TimeSpan.Zero);
        await service.Pay(1, new ReceivablePaymentRequest { PaidAt = paidAt, PaidAmount = 200m });

        var refused = await service.Pay(1, new ReceivablePaymentRequest { PaidAt = paidAt, PaidAmount = 200m });

        Assert.Null(refused.Receivable);
        Assert.Equal("O boleto já está pago.", refused.Error);
    }

    private static async Task<(ReceivableService Service, AppDbContext Db)> CreateService()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        db.Roles.Add(new Role { Id = 5, Code = "financeiro", Name = "Financeiro" });
        db.Users.Add(new User { Id = 5, Name = "Lia", Email = "lia@salgados.com", PasswordHash = "hash", RoleId = 5, IsActive = true });
        db.Customers.Add(new Customer { Id = 1, Name = "Mercado Silva", Segment = "atacado", CreatedById = 5, IsActive = true });
        db.Receivables.Add(new Receivable
        {
            Id = 1,
            OrderId = 1,
            CustomerId = 1,
            Amount = 200m,
            DueDate = new DateOnly(2026, 12, 29),
            DaysApplied = 7,
            Status = "aberto"
        });
        await db.SaveChangesAsync();
        return (new ReceivableService(db), db);
    }
}
