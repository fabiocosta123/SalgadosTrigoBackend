namespace SalgadosTrigo.Api.Entities.Production
{
    public class ProductionConsumption
    {
        public long Id { get; set; }
        public long ProductionOrderId { get; set; }
        public long RawMaterialId { get; set; }
        public decimal QuantityConsumed { get; set; }
        public decimal? UnitCost { get; set; }
    }
}