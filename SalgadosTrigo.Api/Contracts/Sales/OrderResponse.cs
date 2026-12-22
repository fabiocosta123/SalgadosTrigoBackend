namespace SalgadosTrigo.Api.Contracts.Sales
{
    public class OrderResponse
    {
        public long Id { get; set; }

        public long CustomerId { get; set; }

        public long SellerId { get; set; }

        public required string Segment { get; set; }

        public required string PaymentMethod { get; set; }

        public required string Status { get; set; }

        public DateTimeOffset OrderedAt { get; set; }

        public DateOnly? RequestedDeliveryDate { get; set; }

        public DateOnly? ScheduledProductionDate { get; set; }

        public decimal Subtotal { get; set; }

        public decimal DiscountAmount { get; set; }

        public decimal TotalAmount { get; set; }

        public DateTimeOffset? CancelledAt { get; set; }

        public DateTimeOffset CreatedAt { get; set; }

        public required List<OrderItemResponse> Items { get; set; }
    }

    public class OrderItemResponse
    {
        public long Id { get; set; }

        public long ProductId { get; set; }

        public decimal Quantity { get; set; }

        public decimal UnitPrice { get; set; }

        public decimal LineTotal { get; set; }
    }
}