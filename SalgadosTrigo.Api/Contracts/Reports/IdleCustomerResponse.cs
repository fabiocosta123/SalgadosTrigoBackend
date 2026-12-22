namespace SalgadosTrigo.Api.Contracts.Reports
{
    public class IdleCustomerResponse
    {
        public long CustomerId { get; set; }

        public required string Name { get; set; }

        public required string Segment { get; set; }

        public string? City { get; set; }

        public bool IsActive { get; set; }

        public DateTimeOffset? LastOrderedAt { get; set; }
    }
}
