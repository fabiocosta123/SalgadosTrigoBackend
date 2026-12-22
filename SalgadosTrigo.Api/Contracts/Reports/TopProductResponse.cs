namespace SalgadosTrigo.Api.Contracts.Reports
{
    public class TopProductResponse
    {
        public long ProductId { get; set; }

        public required string Name { get; set; }

        public string? Category { get; set; }

        public decimal Quantity { get; set; }
    }
}