namespace SalgadosTrigo.Api.Contracts.Production
{
    public class ProductionOrderRequest
    {
        public long FinishedProductId { get; set; }
        public decimal Quantity { get; set; }
    }
}