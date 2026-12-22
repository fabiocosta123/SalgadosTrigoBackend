namespace SalgadosTrigo.Api.Entities.Finance
{
    public class PaymentTermRule
    {
        public long Id { get; set; }
        public decimal MinAmount { get; set; }
        public decimal? MaxAmount { get; set; }
        public int Days { get; set; }
        public bool IsActive { get; set; }
        public int SortOrder { get; set; }
    }
}
