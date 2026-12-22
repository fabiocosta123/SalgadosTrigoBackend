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
    public class ProductionReportsController(ProductionReportService reports) : ControllerBase
    {
        [HttpGet("loss")]
        public async Task<ActionResult<IReadOnlyList<LossReportResponse>>> Loss(DateOnly from, DateOnly to)
        {
            if (from == default || to == default || to < from)
            {
                return Problem(
                    title: "Não foi possível consultar a perda",
                    detail: "Informe o período.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            return Ok(await reports.Loss(from, to));
        }
    }
}
