namespace SalgadosTrigo.Api.Contracts.Reports
{
    public class LossReportResponse
    {
        public long ProductionOrderId { get; set; }

        public long FinishedProductId { get; set; }

        public decimal QuantityProduced { get; set; }

        public decimal ExpectedLossPercent { get; set; }

        public decimal? ActualLossQuantity { get; set; }

        public DateTimeOffset CreatedAt { get; set; }
    }
}
