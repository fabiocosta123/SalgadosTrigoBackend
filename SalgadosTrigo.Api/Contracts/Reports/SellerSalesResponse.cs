namespace SalgadosTrigo.Api.Contracts.Reports
{
    public class SellerSalesResponse
    {
        public long SellerId { get; set; }

        public required string SellerName { get; set; }

        public required string PaymentMethod { get; set; }

        public decimal TotalAmount { get; set; }

        public int OrderCount { get; set; }
    }
}
