namespace SalgadosTrigo.Api.Contracts.Stock
{
    public class FactoryFinishedStockResponse
    {
        public long ProductId { get; set; }

        public required string Name { get; set; }

        public required string Unit { get; set; }

        public decimal Quantity { get; set; }

        public decimal? LastProductionCost { get; set; }
    }
}
