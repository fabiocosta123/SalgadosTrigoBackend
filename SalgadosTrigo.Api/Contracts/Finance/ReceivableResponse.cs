namespace SalgadosTrigo.Api.Contracts.Finance
{
    public class ReceivableResponse
    {
        public long Id { get; set; }

        public long OrderId { get; set; }

        public long CustomerId { get; set; }

        public required string CustomerName { get; set; }

        public decimal Amount { get; set; }

        public DateOnly DueDate { get; set; }

        public int DaysApplied { get; set; }

        public required string Status { get; set; }

        public DateTimeOffset? PaidAt { get; set; }

        public decimal? PaidAmount { get; set; }
    }
}
