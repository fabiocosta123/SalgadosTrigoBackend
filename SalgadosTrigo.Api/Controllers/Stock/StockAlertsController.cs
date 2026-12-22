using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalgadosTrigo.Api.Authorization;
using SalgadosTrigo.Api.Contracts.Stock;
using SalgadosTrigo.Api.Services.Stock;

namespace SalgadosTrigo.Api.Controllers.Stock
{
    [ApiController]
    [Authorize(Policy = RolePolicies.Costs)]
    [Route("api/stock-alerts")]
    public class StockAlertsController(StockAlertService alerts) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<StockAlertResponse>>> List()
        {
            return Ok(await alerts.List());
        }
    }
}
