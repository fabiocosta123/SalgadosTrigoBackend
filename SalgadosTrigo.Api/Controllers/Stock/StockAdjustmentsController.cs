using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalgadosTrigo.Api.Authorization;
using SalgadosTrigo.Api.Contracts.Stock;
using SalgadosTrigo.Api.Services.Stock;

namespace SalgadosTrigo.Api.Controllers.Stock
{
    [ApiController]
    [Authorize(Policy = RolePolicies.Costs)]
    [Route("api/stock-adjustments")]
    public class StockAdjustmentsController(StockAdjustmentService adjustments) : ControllerBase
    {
        [HttpPost]
        public async Task<ActionResult<StockAdjustmentResponse>> Create(StockAdjustmentRequest request)
        {
            var createdById = CurrentUserId();
            if (createdById is null)
            {
                return Problem(
                    title: "Não foi possível lançar o ajuste",
                    detail: "Sessão sem usuário.",
                    statusCode: StatusCodes.Status401Unauthorized);
            }

            var result = await adjustments.Register(request, createdById.Value);
            if (result.Adjustment is null)
            {
                return Problem(
                    title: "Não foi possível lançar o ajuste",
                    detail: result.Error,
                    statusCode: StatusCodes.Status400BadRequest);
            }

            return Created($"/api/stock-adjustments/{result.Adjustment.MovementId}", result.Adjustment);
        }

        private long? CurrentUserId()
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return long.TryParse(value, out var id) ? id : null;
        }
    }
}
