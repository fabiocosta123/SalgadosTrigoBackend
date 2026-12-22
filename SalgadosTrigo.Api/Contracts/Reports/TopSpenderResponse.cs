namespace SalgadosTrigo.Api.Contracts.Reports
{
    public class TopSpenderResponse
    {
        public long CustomerId { get; set; }

        public required string Name { get; set; }

        public required string Segment { get; set; }

        public string? City { get; set; }

        public decimal TotalAmount { get; set; }
    }
}
