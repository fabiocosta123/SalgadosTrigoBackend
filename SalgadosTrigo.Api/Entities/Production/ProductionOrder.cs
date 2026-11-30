namespace SalgadosTrigo.Api.Entities.Production
{
    public class ProductionOrder
    {
        public long Id { get; set; }
        public long FinishedProductId { get; set; }
        public decimal QuantityProduced { get; set; }
        public decimal ExpectedLossPercent { get; set; }
        public decimal? ActualLossQuantity { get; set; }
        public long CreatedById { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
    }
}