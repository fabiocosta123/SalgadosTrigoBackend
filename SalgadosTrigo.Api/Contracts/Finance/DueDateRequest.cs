namespace SalgadosTrigo.Api.Contracts.Finance
{
    public class DueDateRequest
    {
        public decimal Amount { get; set; }
        public DateOnly? DueDate { get; set; }
    }
}
