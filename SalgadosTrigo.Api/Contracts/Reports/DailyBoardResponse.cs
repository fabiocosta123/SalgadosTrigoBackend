using SalgadosTrigo.Api.Contracts.Finance;
using SalgadosTrigo.Api.Contracts.Production;
using SalgadosTrigo.Api.Contracts.Stock;

namespace SalgadosTrigo.Api.Contracts.Reports
{
    public class DailyBoardResponse
    {
        public DateOnly Date { get; set; }

        public decimal SalesAmount { get; set; }

        public int SalesCount { get; set; }

        public int OpenOrderCount { get; set; }

        public required ProductionDayResponse Production { get; set; }

        public required IReadOnlyList<StockAlertResponse> LowStock { get; set; }

        public required IReadOnlyList<ReceivableResponse> DueSoon { get; set; }

        public required IReadOnlyList<ReceivableResponse> Overdue { get; set; }
    }
}
