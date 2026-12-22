using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Contracts.Reports;
using SalgadosTrigo.Api.Data;

namespace SalgadosTrigo.Api.Services.Reports
{
    public class PurchaseReportService(AppDbContext db)
    {
        public async Task<IReadOnlyList<SupplierCostResponse>> SupplierCost(DateOnly from, DateOnly to)
        {
            return await db.PurchaseEntries
                .Where(entry => entry.EntryDate >= from && entry.EntryDate <= to)
                .Join(db.Suppliers, entry => entry.SupplierId, supplier => supplier.Id, (entry, supplier) => new { entry, supplier })
                .GroupBy(row => new { row.supplier.Id, row.supplier.Name })
                .Select(grouped => new SupplierCostResponse
                {
                    SupplierId = grouped.Key.Id,
                    SupplierName = grouped.Key.Name,
                    TotalAmount = grouped.Sum(row => row.entry.TotalAmount)
                })
                .OrderByDescending(row => row.TotalAmount)
                .ThenBy(row => row.SupplierName)
                .ToListAsync();
        }
    }
}
