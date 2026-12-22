using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalgadosTrigo.Api.Authorization;
using SalgadosTrigo.Api.Contracts.Stock;
using SalgadosTrigo.Api.Services.Stock;

namespace SalgadosTrigo.Api.Controllers.Stock
{
    [ApiController]
    [Authorize(Policy = RolePolicies.Costs)]
    [Route("api/factory-finished-stock")]
    public class FactoryFinishedStockController(FactoryFinishedStockService stock) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<FactoryFinishedStockResponse>>> List()
        {
            return Ok(await stock.List());
        }
    }
}
