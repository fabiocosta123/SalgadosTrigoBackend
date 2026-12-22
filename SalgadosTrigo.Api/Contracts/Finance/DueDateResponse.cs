namespace SalgadosTrigo.Api.Contracts.Finance
{
    public class DueDateResponse
    {
        public decimal Amount { get; set; }

        public long RuleId { get; set; }

        public int Days { get; set; }

        public DateOnly DueDate { get; set; }
    }
}