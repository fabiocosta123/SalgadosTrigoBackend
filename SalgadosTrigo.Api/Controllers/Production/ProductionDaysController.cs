using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalgadosTrigo.Api.Authorization;
using SalgadosTrigo.Api.Contracts.Production;
using SalgadosTrigo.Api.Services.Production;

namespace SalgadosTrigo.Api.Controllers.Production
{
    [ApiController]
    [Authorize(Policy = RolePolicies.Costs)]
    [Route("api/production-days")]
    public class ProductionDaysController(ProductionDayService days) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<ProductionDayResponse>> Get(DateOnly date)
        {
            if (date == default)
            {
                return Problem(
                    title: "Não foi possível consultar a produção do dia",
                    detail: "Informe a data.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            return Ok(await days.Find(date));
        }
    }
}
