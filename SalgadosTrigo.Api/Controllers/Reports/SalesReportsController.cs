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
    }
}