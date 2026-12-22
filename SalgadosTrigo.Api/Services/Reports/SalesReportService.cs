using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Contracts.Reports;
using SalgadosTrigo.Api.Data;

namespace SalgadosTrigo.Api.Services.Reports
{
    public class SalesReportService(AppDbContext db)
    {
        public async Task<IReadOnlyList<TopCustomerResponse>> TopCustomers()
        {
            return await (
                from order in db.Orders
                where order.Status == "confirmado"
                join customer in db.Customers on order.CustomerId equals customer.Id
                group order by new { customer.Id, customer.Name, customer.Segment, customer.City } into grouped
                orderby grouped.Count() descending, grouped.Key.Name
                select new TopCustomerResponse
                {
                    CustomerId = grouped.Key.Id,
                    Name = grouped.Key.Name,
                    Segment = grouped.Key.Segment,
                    City = grouped.Key.City,
                    OrderCount = grouped.Count()
                }).ToListAsync();
        }

        public async Task<IReadOnlyList<TopProductResponse>> TopProducts()
        {
            return await (
                from item in db.OrderItems
                join order in db.Orders on item.OrderId equals order.Id
                where order.Status == "confirmado"
                join product in db.Products on item.ProductId equals product.Id
                group item by new { product.Id, product.Name, product.Category } into grouped
                orderby grouped.Sum(item => item.Quantity) descending, grouped.Key.Name
                select new TopProductResponse
                {
                    ProductId = grouped.Key.Id,
                    Name = grouped.Key.Name,
                    Category = grouped.Key.Category,
                    Quantity = grouped.Sum(item => item.Quantity)
                }).ToListAsync();
        }
    }
}