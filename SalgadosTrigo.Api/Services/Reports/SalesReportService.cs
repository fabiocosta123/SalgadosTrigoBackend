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

        public async Task<IReadOnlyList<TopSpenderResponse>> TopSpenders()
        {
            return await (
                from order in db.Orders
                where order.Status == "confirmado"
                join customer in db.Customers on order.CustomerId equals customer.Id
                group order by new { customer.Id, customer.Name, customer.Segment, customer.City } into grouped
                orderby grouped.Sum(order => order.TotalAmount) descending, grouped.Key.Name
                select new TopSpenderResponse
                {
                    CustomerId = grouped.Key.Id,
                    Name = grouped.Key.Name,
                    Segment = grouped.Key.Segment,
                    City = grouped.Key.City,
                    TotalAmount = grouped.Sum(order => order.TotalAmount)
                }).ToListAsync();
        }

        public async Task<IReadOnlyList<SellerSalesResponse>> SellerSales(DateOnly from, DateOnly to)
        {
            var start = new DateTimeOffset(from.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            var end = new DateTimeOffset(to.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            return await (
                from order in db.Orders
                where order.Status == "confirmado" && order.OrderedAt >= start && order.OrderedAt < end
                join seller in db.Users on order.SellerId equals seller.Id
                group order by new { seller.Id, seller.Name, order.PaymentMethod } into grouped
                orderby grouped.Key.Name, grouped.Key.PaymentMethod
                select new SellerSalesResponse
                {
                    SellerId = grouped.Key.Id,
                    SellerName = grouped.Key.Name,
                    PaymentMethod = grouped.Key.PaymentMethod,
                    TotalAmount = grouped.Sum(order => order.TotalAmount),
                    OrderCount = grouped.Count()
                }).ToListAsync();
        }

        public async Task<MarginReportResponse> Margin(DateOnly from, DateOnly to)
        {
            var start = new DateTimeOffset(from.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            var end = new DateTimeOffset(to.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            var items = await (
                from item in db.OrderItems
                join order in db.Orders on item.OrderId equals order.Id
                where order.Status == "confirmado" && order.OrderedAt >= start && order.OrderedAt < end && item.UnitCost != null
                select item).ToListAsync();

            var margin = items.Sum(item => (item.UnitPrice - item.UnitCost!.Value) * item.Quantity);
            var count = items.Count;
            return new MarginReportResponse
            {
                Margin = decimal.Round(margin, 2, MidpointRounding.AwayFromZero),
                AverageMargin = count == 0 ? 0m : decimal.Round(margin / count, 2, MidpointRounding.AwayFromZero),
                ItemCount = count
            };
        }

        public async Task<SalesSummaryResponse> SalesSummary(DateOnly from, DateOnly to)
        {
            var start = new DateTimeOffset(from.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            var end = new DateTimeOffset(to.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            var orders = await db.Orders
                .Where(order => order.Status == "confirmado" && order.OrderedAt >= start && order.OrderedAt < end)
                .ToListAsync();

            var revenue = orders.Sum(order => order.TotalAmount);
            var count = orders.Count;
            var days = orders
                .GroupBy(order => DateOnly.FromDateTime(order.OrderedAt.UtcDateTime))
                .OrderBy(group => group.Key)
                .Select(group => new SalesDayResponse
                {
                    Date = group.Key,
                    Revenue = group.Sum(order => order.TotalAmount),
                    OrderCount = group.Count()
                })
                .ToList();

            return new SalesSummaryResponse
            {
                Revenue = revenue,
                OrderCount = count,
                AverageTicket = count == 0 ? 0m : decimal.Round(revenue / count, 2, MidpointRounding.AwayFromZero),
                Days = days
            };
        }

        public async Task<string> ExportSalesSummary(DateOnly from, DateOnly to)
        {
            var summary = await SalesSummary(from, to);
            var lines = new List<string>
            {
                $"Faturamento;{summary.Revenue.ToString(System.Globalization.CultureInfo.InvariantCulture)}",
                $"Pedidos;{summary.OrderCount}",
                $"TicketMedio;{summary.AverageTicket.ToString(System.Globalization.CultureInfo.InvariantCulture)}",
                "Data;Faturamento;Pedidos"
            };
            lines.AddRange(summary.Days.Select(day =>
                $"{day.Date:yyyy-MM-dd};{day.Revenue.ToString(System.Globalization.CultureInfo.InvariantCulture)};{day.OrderCount}"));
            return string.Join('\n', lines);
        }

        public async Task<IReadOnlyList<IdleCustomerResponse>> IdleCustomers(int days)
        {
            var cutoff = DateTimeOffset.UtcNow.AddDays(-days);
            var customers = await db.Customers.ToListAsync();
            var lastOrders = await db.Orders
                .Where(order => order.Status == "confirmado")
                .GroupBy(order => order.CustomerId)
                .Select(group => new { CustomerId = group.Key, LastOrderedAt = group.Max(order => order.OrderedAt) })
                .ToListAsync();
            var lastByCustomer = lastOrders.ToDictionary(row => row.CustomerId, row => row.LastOrderedAt);

            return customers
                .Where(customer => !lastByCustomer.TryGetValue(customer.Id, out var last) || last < cutoff)
                .OrderBy(customer => customer.Name)
                .Select(customer => new IdleCustomerResponse
                {
                    CustomerId = customer.Id,
                    Name = customer.Name,
                    Segment = customer.Segment,
                    City = customer.City,
                    IsActive = customer.IsActive,
                    LastOrderedAt = lastByCustomer.TryGetValue(customer.Id, out var last) ? last : null
                })
                .ToList();
        }
    }
}