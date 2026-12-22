using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalgadosTrigo.Api.Authorization;
using SalgadosTrigo.Api.Contracts.Stock;
using SalgadosTrigo.Api.Services.Stock;

namespace SalgadosTrigo.Api.Controllers.Stock
{
    [ApiController]
    [Authorize(Policy = RolePolicies.Costs)]
    [Route("api/purchase-suggestions")]
    public class PurchaseSuggestionsController(PurchaseSuggestionService suggestions) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<PurchaseSuggestionResponse>>> List(DateOnly date)
        {
            if (date == default)
            {
                return Problem(
                    title: "Não foi possível sugerir a compra",
                    detail: "Informe a data.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            return Ok(await suggestions.List(date));
        }
    }
}
