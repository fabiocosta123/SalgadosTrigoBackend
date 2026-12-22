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
    public class SalesReportsController(SalesReportService reports) : ControllerBase
    {
        [HttpGet("top-customers")]
        public async Task<ActionResult<IReadOnlyList<TopCustomerResponse>>> TopCustomers()
        {
            return Ok(await reports.TopCustomers());
        }

        [HttpGet("top-products")]
        public async Task<ActionResult<IReadOnlyList<TopProductResponse>>> TopProducts()
        {
            return Ok(await reports.TopProducts());
        }

        [HttpGet("top-spenders")]
        public async Task<ActionResult<IReadOnlyList<TopSpenderResponse>>> TopSpenders()
        {
            return Ok(await reports.TopSpenders());
        }

        [HttpGet("idle-customers")]
        public async Task<ActionResult<IReadOnlyList<IdleCustomerResponse>>> IdleCustomers(int days)
        {
            if (days <= 0)
            {
                return Problem(
                    title: "Não foi possível consultar os clientes parados",
                    detail: "Informe o período em dias.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            return Ok(await reports.IdleCustomers(days));
        }
    }
}