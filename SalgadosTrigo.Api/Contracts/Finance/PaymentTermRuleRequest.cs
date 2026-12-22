namespace SalgadosTrigo.Api.Contracts.Finance
{
    public class PaymentTermRuleRequest
    {
        public decimal MinAmount { get; set; }

        public decimal? MaxAmount { get; set; }

        public int Days { get; set; }

        public bool IsActive { get; set; }

        public int SortOrder { get; set; }
    }
}