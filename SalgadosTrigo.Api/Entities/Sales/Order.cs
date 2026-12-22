using System.ComponentModel.DataAnnotations;

namespace SalgadosTrigo.Api.Entities.Sales
{
    public class Order
    {
        public long Id { get; set; }

        public long CustomerId { get; set; }

        public long SellerId { get; set; }

        [StringLength(20)]
        public required string Segment { get; set; }

        [StringLength(20)]
        public required string PaymentMethod { get; set; }

        [StringLength(20)]
        public required string Status { get; set; }

        public DateTimeOffset OrderedAt { get; set; }

        public DateOnly? RequestedDeliveryDate { get; set; }

        public DateOnly? ScheduledProductionDate { get; set; }

        public decimal Subtotal { get; set; }

        public decimal DiscountAmount { get; set; }

        public decimal TotalAmount { get; set; }

        public DateTimeOffset? CancelledAt { get; set; }

        public DateTimeOffset CreatedAt { get; set; }
    }
}