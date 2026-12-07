using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalgadosTrigo.Api.Contracts.Stock;
using SalgadosTrigo.Api.Services.Stock;

namespace SalgadosTrigo.Api.Controllers.Stock
{
    [ApiController]
    [Authorize]
    [Route("api/finished-stock")]
    public class FinishedStockController(FinishedStockService stock) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<FinishedStockResponse>>> List()
        {
            return Ok(await stock.List());
        }
    }
}