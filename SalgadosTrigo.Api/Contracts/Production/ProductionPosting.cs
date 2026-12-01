namespace SalgadosTrigo.Api.Contracts.Production
{
    public class ProductionPosting
    {
        public long ProductionOrderId { get; set; }
        public long FinishedProductId { get; set; }
        public decimal Quantity { get; set; }
        public long CreatedById { get; set; }
        public required List<ProductionConsumptionPosting> Consumption { get; set; }
    }

    public class ProductionConsumptionPosting
    {
        public long RawMaterialId { get; set; }
        public decimal Quantity { get; set; }
        public decimal? UnitCost { get; set; }
    }
}