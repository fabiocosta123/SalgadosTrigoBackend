namespace SalgadosTrigo.Api.Contracts.Stock
{
    public class FinishedStockResponse
    {
        public long ProductId { get; set; }

        public required string Name { get; set; }

        public required string Unit { get; set; }

        public string? Category { get; set; }

        public decimal? CurrentSalePrice { get; set; }

        public decimal Quantity { get; set; }
    }
}