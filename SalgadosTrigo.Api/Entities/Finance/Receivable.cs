using System.ComponentModel.DataAnnotations;

namespace SalgadosTrigo.Api.Entities.Finance
{
    public class Receivable
    {
        public long Id { get; set; }
        public long OrderId { get; set; }
        public long CustomerId { get; set; }
        public long? RuleId { get; set; }
        public decimal Amount { get; set; }
        public DateOnly DueDate { get; set; }
        public int DaysApplied { get; set; }
        [StringLength(20)]
        public required string Status { get; set; } = string.Empty;
        public DateTimeOffset? PaidAt { get; set; }
        public decimal? PaidAmount { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
    }
}
