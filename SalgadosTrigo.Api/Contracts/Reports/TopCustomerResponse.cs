namespace SalgadosTrigo.Api.Contracts.Reports
{
    public class TopCustomerResponse
    {
        public long CustomerId { get; set; }

        public required string Name { get; set; }

        public required string Segment { get; set; }

        public string? City { get; set; }

        public int OrderCount { get; set; }
    }
}