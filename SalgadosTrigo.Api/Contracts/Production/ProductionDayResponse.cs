namespace SalgadosTrigo.Api.Contracts.Production
{
    public class ProductionDayResponse
    {
        public DateOnly Date { get; set; }

        public required List<ProductionDayProductResponse> Products { get; set; }
    }

    public class ProductionDayProductResponse
    {
        public long ProductId { get; set; }

        public required string Name { get; set; }

        public decimal OrderedQuantity { get; set; }

        public decimal ReadyQuantity { get; set; }

        public decimal ToProduceQuantity { get; set; }

        public required List<ProductionDayMaterialResponse> Materials { get; set; }
    }

    public class ProductionDayMaterialResponse
    {
        public long RawMaterialId { get; set; }

        public required string Name { get; set; }

        public decimal NeededQuantity { get; set; }

        public decimal StockQuantity { get; set; }

        public decimal ShortageQuantity { get; set; }
    }
}
