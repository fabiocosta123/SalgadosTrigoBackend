namespace SalgadosTrigo.Api.Contracts.Stock
{
    public class PurchaseSuggestionResponse
    {
        public long ProductId { get; set; }

        public required string Name { get; set; }

        public decimal StockQuantity { get; set; }

        public decimal NeededForProduction { get; set; }

        public decimal? MinimumQuantity { get; set; }

        public decimal SuggestedQuantity { get; set; }
    }
}
