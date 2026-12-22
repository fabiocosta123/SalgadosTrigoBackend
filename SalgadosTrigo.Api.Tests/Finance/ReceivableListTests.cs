using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Catalog;
using SalgadosTrigo.Api.Entities.Finance;
using SalgadosTrigo.Api.Entities.Identity;
using SalgadosTrigo.Api.Services.Finance;

namespace SalgadosTrigo.Api.Tests.Finance;

public class ReceivableListTests
{
    [Fact]
    public async Task Open_past_due_appears_overdue_and_paid_does_not()
    {
        var service = await CreateService();
        var today = new DateOnly(2026, 12, 22);

        var rows = await service.List(today);
        var csv = await service.Export(today);

        Assert.Equal("vencido", rows.Single(row => row.Id == 1).Status);
        Assert.Equal("pago", rows.Single(row => row.Id == 2).Status);
        Assert.Contains("vencido", csv);
        Assert.Contains("pago", csv);
        Assert.DoesNotContain("1;Mercado Silva;200.00;7;2026-12-01;aberto", csv);
    }

    private static async Task<ReceivableService> CreateService()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        db.Roles.Add(new Role { Id = 5, Code = "financeiro", Name = "Financeiro" });
        db.Users.Add(new User { Id = 5, Name = "Lia", Email = "lia@salgados.com", PasswordHash = "hash", RoleId = 5, IsActive = true });
        db.Customers.Add(new Customer { Id = 1, Name = "Mercado Silva", Segment = "atacado", CreatedById = 5, IsActive = true });
        db.Receivables.AddRange(
            new Receivable
            {
                Id = 1,
                OrderId = 1,
                CustomerId = 1,
                Amount = 200m,
                DueDate = new DateOnly(2026, 12, 1),
                DaysApplied = 7,
                Status = "aberto"
            },
            new Receivable
            {
                Id = 2,
                OrderId = 2,
                CustomerId = 1,
                Amount = 150m,
                DueDate = new DateOnly(2026, 12, 1),
                DaysApplied = 7,
                Status = "pago",
                PaidAt = new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero),
                PaidAmount = 150m
            });
        await db.SaveChangesAsync();
        return new ReceivableService(db);
    }
}
