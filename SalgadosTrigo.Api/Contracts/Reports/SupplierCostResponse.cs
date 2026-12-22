namespace SalgadosTrigo.Api.Contracts.Reports
{
    public class SupplierCostResponse
    {
        public long SupplierId { get; set; }

        public required string SupplierName { get; set; }

        public decimal TotalAmount { get; set; }
    }
}
