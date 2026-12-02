using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalgadosTrigo.Api.Authorization;
using SalgadosTrigo.Api.Contracts.Production;
using SalgadosTrigo.Api.Services.Production;

namespace SalgadosTrigo.Api.Controllers.Production
{
    [ApiController]
    [Authorize(Policy = RolePolicies.Costs)]
    [Route("api/production-forecasts")]
    public class ProductionForecastsController(ProductionForecastService forecasts) : ControllerBase
    {
        [HttpGet("{finishedProductId:long}")]
        public async Task<ActionResult<ProductionForecastResponse>> Get(long finishedProductId)
        {
            var result = await forecasts.Find(finishedProductId);
            if (result.Forecast is null)
            {
                var status = result.Error == ProductionForecastService.NotFoundMessage
                    ? StatusCodes.Status404NotFound
                    : StatusCodes.Status400BadRequest;

                    return Problem(
                        title: "Não foi possível consultar previsão",
                        detail: result.Error,
                        statusCode: status
                    );
            }
            return Ok(result.Forecast);
        }
    }
}