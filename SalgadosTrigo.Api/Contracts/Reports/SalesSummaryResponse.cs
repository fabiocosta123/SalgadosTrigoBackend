namespace SalgadosTrigo.Api.Contracts.Reports
{
    public class SalesSummaryResponse
    {
        public decimal Revenue { get; set; }

        public int OrderCount { get; set; }

        public decimal AverageTicket { get; set; }

        public required List<SalesDayResponse> Days { get; set; }
    }

    public class SalesDayResponse
    {
        public DateOnly Date { get; set; }

        public decimal Revenue { get; set; }

        public int OrderCount { get; set; }
    }
}
