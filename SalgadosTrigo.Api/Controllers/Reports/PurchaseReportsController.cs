using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalgadosTrigo.Api.Authorization;
using SalgadosTrigo.Api.Contracts.Reports;
using SalgadosTrigo.Api.Services.Reports;

namespace SalgadosTrigo.Api.Controllers.Reports
{
    [ApiController]
    [Authorize(Policy = RolePolicies.Finance)]
    [Route("api/reports")]
    public class PurchaseReportsController(PurchaseReportService reports) : ControllerBase
    {
        [HttpGet("supplier-cost")]
        public async Task<ActionResult<IReadOnlyList<SupplierCostResponse>>> SupplierCost(DateOnly from, DateOnly to)
        {
            if (from == default || to == default || to < from)
            {
                return Problem(
                    title: "Não foi possível consultar o custo por fornecedor",
                    detail: "Informe o período.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            return Ok(await reports.SupplierCost(from, to));
        }
    }
}
