namespace SalgadosTrigo.Api.Contracts.Reports
{
    public class MarginReportResponse
    {
        public decimal Margin { get; set; }

        public decimal AverageMargin { get; set; }

        public int ItemCount { get; set; }
    }
}
