namespace SalgadosTrigo.Api.Contracts.Production
{
    public class ProductionForecastResponse
    {
        public long FinishedProductId { get; set; }
        public decimal Quantity { get; set; }
        public decimal ExpectedLossPercent { get; set; }
    }
}