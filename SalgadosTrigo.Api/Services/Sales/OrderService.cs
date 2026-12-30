using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Contracts.Sales;
using SalgadosTrigo.Api.Contracts.Stock;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Finance;
using SalgadosTrigo.Api.Entities.Sales;
using SalgadosTrigo.Api.Services.Finance;
using SalgadosTrigo.Api.Services.Stock;

namespace SalgadosTrigo.Api.Services.Sales
{
    public class OrderService(AppDbContext db, ReceivableService receivable, StockPostingService stock)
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
                RequestedDeliveryDate = request.RequestedDeliveryDate,
                ScheduledProductionDate = request.ScheduledProductionDate,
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

            if (status == "confirmado")
            {
                var deducted = await DeductFinished(order, sellerId);
                if (deducted is not null)
                {
                    if (transaction is not null)
                    {
                        await transaction.RollbackAsync();
                    }

                    return OrderRegistration.Rejected(deducted);
                }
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

        public const string OtherSellerMessage = "Este pedido é de outro vendedor.";

        public async Task<OrderRegistration> Confirm(long orderId, long userId, string roleCode)
        {
            var order = await db.Orders.SingleOrDefaultAsync(item => item.Id == orderId);
            if (order is null)
            {
                return OrderRegistration.Rejected("Pedido não encontrado.");
            }

            if (roleCode == "vendedor" && order.SellerId != userId)
            {
                return OrderRegistration.Forbidden(OtherSellerMessage);
            }

            if (order.Status != "rascunho")
            {
                return OrderRegistration.Rejected("Só o rascunho pode ser confirmado.");
            }

            var userExists = await db.Users.AnyAsync(user => user.Id == userId && user.IsActive);
            if (!userExists)
            {
                return OrderRegistration.Rejected("Usuário não encontrado.");
            }

            PaymentTermRule? rule = null;
            if (order.PaymentMethod == "boleto")
            {
                rule = await receivable.FindRule(order.TotalAmount);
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
            order.Status = "confirmado";
            await db.SaveChangesAsync();

            if (rule is not null)
            {
                db.Receivables.Add(receivable.Open(order, rule, now));
                await db.SaveChangesAsync();
            }

            var deducted = await DeductFinished(order, userId);
            if (deducted is not null)
            {
                if (transaction is not null)
                {
                    await transaction.RollbackAsync();
                }

                return OrderRegistration.Rejected(deducted);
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

        public async Task<OrderRegistration> Cancel(long orderId, long userId, string roleCode)
        {
            var order = await db.Orders.SingleOrDefaultAsync(item => item.Id == orderId);
            if (order is null)
            {
                return OrderRegistration.Rejected("Pedido não encontrado.");
            }

            if (roleCode == "vendedor" && order.SellerId != userId)
            {
                return OrderRegistration.Forbidden(OtherSellerMessage);
            }

            if (order.Status == "cancelado")
            {
                return OrderRegistration.Rejected("O pedido já está cancelado.");
            }

            var userExists = await db.Users.AnyAsync(user => user.Id == userId && user.IsActive);
            if (!userExists)
            {
                return OrderRegistration.Rejected("Usuário não encontrado.");
            }

            var ownsTransaction = db.Database.IsRelational();
            await using var transaction = ownsTransaction
                ? await db.Database.BeginTransactionAsync()
                : null;

            if (order.Status == "confirmado")
            {
                var returned = await ReturnFinished(order, userId);
                if (returned is not null)
                {
                    if (transaction is not null)
                    {
                        await transaction.RollbackAsync();
                    }

                    return OrderRegistration.Rejected(returned);
                }
            }

            var now = DateTimeOffset.UtcNow;
            order.Status = "cancelado";
            order.CancelledAt = now;
            await db.SaveChangesAsync();

            var receivable = await db.Receivables.SingleOrDefaultAsync(item => item.OrderId == order.Id && item.Status == "aberto");
            if (receivable is not null)
            {
                receivable.Status = "cancelado";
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

        public async Task<IReadOnlyList<OrderResponse>> ListMine(long sellerId, DateOnly date)
        {
            var start = new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            var end = start.AddDays(1);
            var orders = await db.Orders
                .Where(order => order.SellerId == sellerId && order.OrderedAt >= start && order.OrderedAt < end)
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

        public async Task<decimal> QuantityToProduce(long orderId, long productId)
        {
            var order = await db.Orders.SingleOrDefaultAsync(row => row.Id == orderId);
            if (order is null || order.Status != "confirmado")
            {
                return 0m;
            }

            var item = await db.OrderItems.SingleOrDefaultAsync(row => row.OrderId == orderId && row.ProductId == productId);
            if (item is null)
            {
                return 0m;
            }

            var shipped = await db.StockMovements
                .Where(movement =>
                    movement.ReferenceType == "order"
                    && movement.ReferenceId == orderId
                    && movement.ProductId == productId
                    && movement.Reason == "venda"
                    && movement.Direction == "saida")
                .SumAsync(movement => movement.Quantity);

            var returned = await db.StockMovements
                .Where(movement =>
                    movement.ReferenceType == "order"
                    && movement.ReferenceId == orderId
                    && movement.ProductId == productId
                    && movement.Reason == "venda"
                    && movement.Direction == "entrada")
                .SumAsync(movement => movement.Quantity);

            var remaining = item.Quantity - (shipped - returned);
            return remaining < 0 ? 0m : remaining;
        }

        private async Task<string?> DeductFinished(Order order, long createdById)
        {
            var items = await db.OrderItems
                .Where(item => item.OrderId == order.Id)
                .OrderBy(item => item.Id)
                .ToListAsync();

            foreach (var item in items)
            {
                var balance = await db.StockBalances.SingleOrDefaultAsync(row => row.ProductId == item.ProductId);
                var available = balance?.Quantity ?? 0m;
                var quantity = item.Quantity < available ? item.Quantity : available;
                if (quantity <= 0)
                {
                    continue;
                }

                var posted = await stock.Post(new StockPosting
                {
                    ProductId = item.ProductId,
                    Direction = "saida",
                    Quantity = quantity,
                    Reason = "venda",
                    ReferenceType = "order",
                    ReferenceId = order.Id,
                    CreatedById = createdById
                });

                if (posted.Error is not null)
                {
                    return posted.Error;
                }
            }

            return null;
        }

        private async Task<string?> ReturnFinished(Order order, long createdById)
        {
            var exits = await db.StockMovements
                .Where(movement =>
                    movement.ReferenceType == "order"
                    && movement.ReferenceId == order.Id
                    && movement.Reason == "venda"
                    && movement.Direction == "saida")
                .OrderBy(movement => movement.Id)
                .ToListAsync();

            foreach (var exit in exits)
            {
                var posted = await stock.Post(new StockPosting
                {
                    ProductId = exit.ProductId,
                    Direction = "entrada",
                    Quantity = exit.Quantity,
                    Reason = "venda",
                    ReferenceType = "order",
                    ReferenceId = order.Id,
                    CreatedById = createdById
                });

                if (posted.Error is not null)
                {
                    return posted.Error;
                }
            }

            return null;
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
                RequestedDeliveryDate = order.RequestedDeliveryDate,
                ScheduledProductionDate = order.ScheduledProductionDate,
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

        public bool IsForbidden { get; init; }

        public static OrderRegistration Saved(OrderResponse order)
        {
            return new OrderRegistration { Order = order };
        }

        public static OrderRegistration Rejected(string error)
        {
            return new OrderRegistration { Error = error };
        }

        public static OrderRegistration Forbidden(string error)
        {
            return new OrderRegistration { Error = error, IsForbidden = true };
        }
    }
}
