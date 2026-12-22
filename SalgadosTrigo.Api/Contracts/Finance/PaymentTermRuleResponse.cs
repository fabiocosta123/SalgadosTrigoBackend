namespace SalgadosTrigo.Api.Contracts.Finance
{
    public class PaymentTermRuleResponse
    {
        public long Id { get; set; }

        public decimal MinAmount { get; set; }

        public decimal? MaxAmount { get; set; }

        public int Days { get; set; }

        public bool IsActive { get; set; }

        public int SortOrder { get; set; }
    }
}