namespace SalgadosTrigo.Api.Contracts.Finance
{
    public class ReceivablePaymentRequest
    {
        public DateTimeOffset PaidAt { get; set; }

        public decimal PaidAmount { get; set; }
    }
}
