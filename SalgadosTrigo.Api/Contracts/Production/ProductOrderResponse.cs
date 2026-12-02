namespace SalgadosTrigo.Api.Contracts.Production
{
    public class ProductionOrderResponse
    {
        public long Id { get; set; }
        public long FinishedProductId { get; set; }
        public decimal QuantityProduced { get; set; }
        public decimal ExpectedLossPercent { get; set; }
        public decimal? ActualLossQuantity { get; set; }
        public long CreatedById { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public required List<ProductionConsumptionResponse> Consumptions { get; set; }
    }

    public class ProductionConsumptionResponse
    {
        public long Id { get; set; }
        public long RawMaterialId { get; set; }
        public decimal QuantityConsumed { get; set; }
        public decimal? UnitCost { get; set; }
    }
}