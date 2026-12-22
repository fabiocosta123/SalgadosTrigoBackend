using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Contracts.Sales;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Finance;
using SalgadosTrigo.Api.Entities.Sales;
using SalgadosTrigo.Api.Migrations;
using SalgadosTrigo.Api.Services.Finance;

namespace SalgadosTrigo.Api.Services.Sales
{
    public class OrderService(AppDbContext db, ReceivableService receivable)
    {
        private static readonly string[] PaymentMethods = ["dinheiro", "pix", "boleto", "prazo", "cartao"];
        private static readonly string[] Statuses = ["rascunho", "confirmado", "cancelado"];

        public async Task<OrderRegistration> Register(OrderRequest request, long sellerId)
        {
            if (request.Items is null || request.Items.Count == 0)
            {
                return OrderRegistration.Rejected("Informe ao menos um produto.");
            }

            var paymentMethod = request.PaymentMethod?.Trim() ?? "";
            if (!PaymentMethods.Contains(paymentMethod))
            {
                return OrderRegistration.Rejected("Informe a forma de pagamento.");
            }

            var status = request.Status?.Trim() ?? "";
            if (!Statuses.Contains(status))
            {
                return OrderRegistration.Rejected("Informe a situação do pedido.");
            }

            if (request.DiscountAmount < 0)
            {
                return OrderRegistration.Rejected("Informe o desconto.");
            }

            var customer = await db.Customers.SingleOrDefaultAsync(item => item.Id == request.CustomerId && item.IsActive);
            if (customer is null)
            {
                return OrderRegistration.Rejected("Cliente não encontrado.");
            }

            var sellerExists = await db.Users.AnyAsync(user => user.Id == sellerId && user.IsActive);
            if (!sellerExists)
            {
                return OrderRegistration.Rejected("Usuário não encontrado.");
            }

            var productIds = request.Items.Select(item => item.ProductId).Distinct().ToArray();
            var products = await db.Products
                .Where(product => productIds.Contains(product.Id))
                .ToListAsync();
            var movements = await db.StockMovements
                .Where(movement => productIds.Contains(movement.ProductId) && movement.UnitCost != null)
                .ToListAsync();

            var lines = new List<(long ProductId, decimal Quantity, decimal UnitPrice, decimal? UnitCost, decimal LineTotal)>();
            var seen = new HashSet<long>();
            foreach (var item in request.Items)
            {
                if (item.Quantity <= 0)
                {
                    return OrderRegistration.Rejected("Informe a quantidade do item.");
                }

                if (!seen.Add(item.ProductId))
                {
                    return OrderRegistration.Rejected("Este produto já está no pedido.");
                }

                var product = products.SingleOrDefault(candidate => candidate.Id == item.ProductId);
                if (product is null || !product.IsActive)
                {
                    return OrderRegistration.Rejected("Produto acabado não encontrado.");
                }

                if (product.Kind != "produto_acabado")
                {
                    return OrderRegistration.Rejected("O item do pedido só aceita produto acabado.");
                }

                if (product.CurrentSalePrice is null)
                {
                    return OrderRegistration.Rejected("Informe o preço de venda.");
                }

                var unitPrice = product.CurrentSalePrice.Value;
                var lineTotal = decimal.Round(item.Quantity * unitPrice, 2, MidpointRounding.AwayFromZero);
                var unitCost = movements
                    .Where(movement => movement.ProductId == item.ProductId)
                    .OrderByDescending(movement => movement.CreatedAt)
                    .ThenByDescending(movement => movement.Id)
                    .Select(movement => movement.UnitCost)
                    .FirstOrDefault();
                lines.Add((item.ProductId, item.Quantity, unitPrice, unitCost, lineTotal));
            }

            var subtotal = lines.Sum(line => line.LineTotal);
            if (request.DiscountAmount > subtotal)
            {
                return OrderRegistration.Rejected("O desconto não pode passar do subtotal.");
            }

            var total = decimal.Round(subtotal - request.DiscountAmount, 2, MidpointRounding.AwayFromZero);

            PaymentTermRule? rule = null;
            if (paymentMethod == "boleto" && status == "confirmado")
            {
                rule = await receivable.FindRule(total);
                if (rule is null)
                {
                    return OrderRegistration.Rejected("Não há faixa de boleto para este valor.");
                }
            }
            var ownsTransaction = db.Database.IsRelational();
            await using var transaction = ownsTransaction
                ? await db.Database.BeginTransactionAsync()
                : null;

            var now = DateTimeOffset.UtcNow;
            var order = new Order
            {
                CustomerId = customer.Id,
                SellerId = sellerId,
                Segment = customer.Segment,
                PaymentMethod = paymentMethod,
                Status = status,
                OrderedAt = now,
                Subtotal = subtotal,
                DiscountAmount = request.DiscountAmount,
                TotalAmount = total,
                CancelledAt = status == "cancelado" ? now : null,
                CreatedAt = now
            };
            db.Orders.Add(order);
            await db.SaveChangesAsync();

            foreach (var line in lines)
            {
                db.OrderItems.Add(new OrderItem
                {
                    OrderId = order.Id,
                    ProductId = line.ProductId,
                    Quantity = line.Quantity,
                    UnitPrice = line.UnitPrice,
                    UnitCost = line.UnitCost,
                    LineTotal = line.LineTotal
                });
            }

            await db.SaveChangesAsync();

            if (rule is not null)
            {
                db.Receivables.Add(receivable.Open(order, rule, now));
                await db.SaveChangesAsync();
            }

            if (transaction is not null)
            {
                await transaction.CommitAsync();
            }

          

            var savedItems = await db.OrderItems
                .Where(item => item.OrderId == order.Id)
                .OrderBy(item => item.Id)
                .ToListAsync();
            return OrderRegistration.Saved(ToResponse(order, savedItems));
        }

        public async Task<IReadOnlyList<OrderResponse>> ListConfirmed()
        {
            var orders = await db.Orders
                .Where(order => order.Status == "confirmado")
                .OrderBy(order => order.OrderedAt)
                .ThenBy(order => order.Id)
                .ToListAsync();
            var orderIds = orders.Select(order => order.Id).ToArray();
            var items = await db.OrderItems
                .Where(item => orderIds.Contains(item.OrderId))
                .ToListAsync();

            return orders
                .Select(order => ToResponse(order, items.Where(item => item.OrderId == order.Id).OrderBy(item => item.Id)))
                .ToList();
        }

        private static OrderResponse ToResponse(Order order, IEnumerable<OrderItem> items)
        {
            return new OrderResponse
            {
                Id = order.Id,
                CustomerId = order.CustomerId,
                SellerId = order.SellerId,
                Segment = order.Segment,
                PaymentMethod = order.PaymentMethod,
                Status = order.Status,
                OrderedAt = order.OrderedAt,
                Subtotal = order.Subtotal,
                DiscountAmount = order.DiscountAmount,
                TotalAmount = order.TotalAmount,
                CancelledAt = order.CancelledAt,
                CreatedAt = order.CreatedAt,
                Items = items.Select(item => new OrderItemResponse
                {
                    Id = item.Id,
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    LineTotal = item.LineTotal
                }).ToList()
            };
        }
    }

    public class OrderRegistration
    {
        public OrderResponse? Order { get; init; }

        public string? Error { get; init; }

        public static OrderRegistration Saved(OrderResponse order)
        {
            return new OrderRegistration { Order = order };
        }

        public static OrderRegistration Rejected(string error)
        {
            return new OrderRegistration { Error = error };
        }
    }
}