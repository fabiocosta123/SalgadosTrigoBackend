namespace SalgadosTrigo.Api.Contracts.Sales
{
    public class OrderRequest
    {
        public long CustomerId { get; set; }

        public required string PaymentMethod { get; set; }

        public required string Status { get; set; }

        public decimal DiscountAmount { get; set; }

        public DateOnly? RequestedDeliveryDate { get; set; }

        public DateOnly? ScheduledProductionDate { get; set; }

        public required List<OrderItemRequest> Items { get; set; }
    }

    public class OrderItemRequest
    {
        public long ProductId { get; set; }

        public decimal Quantity { get; set; }
    }
}