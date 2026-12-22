namespace SalgadosTrigo.Api.Contracts.Stock
{
    public class StockAdjustmentRequest
    {
        public long ProductId { get; set; }

        public required string Direction { get; set; }

        public decimal Quantity { get; set; }

        public decimal? UnitCost { get; set; }

        public string? Notes { get; set; }
    }

    public class StockAdjustmentResponse
    {
        public long MovementId { get; set; }

        public long ProductId { get; set; }

        public required string Direction { get; set; }

        public decimal Quantity { get; set; }

        public decimal BalanceAfter { get; set; }

        public decimal? AverageCost { get; set; }
    }
}
