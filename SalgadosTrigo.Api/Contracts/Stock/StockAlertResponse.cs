namespace SalgadosTrigo.Api.Contracts.Stock
{
    public class StockAlertResponse
    {
        public long ProductId { get; set; }

        public required string Name { get; set; }

        public required string Kind { get; set; }

        public decimal Quantity { get; set; }

        public decimal MinimumQuantity { get; set; }
    }
}
