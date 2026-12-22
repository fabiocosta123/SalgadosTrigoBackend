using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalgadosTrigo.Api.Authorization;
using SalgadosTrigo.Api.Contracts.Production;
using SalgadosTrigo.Api.Services.Production;

namespace SalgadosTrigo.Api.Controllers.Production
{
    [ApiController]
    [Authorize(Policy = RolePolicies.Costs)]
    [Route("api/production-orders")]
    public class ProductionOrdersController(ProductionOrderService orders) : ControllerBase
    {
        [HttpPost]
        public async Task<ActionResult<ProductionOrderResponse>> Create(ProductionOrderRequest request)
        {
            var createdById = CurrentUserId();
            if (createdById is null)
            {
                return Problem(
                    title: "Não foi possível registrar a produção",
                    detail: "Sessão sem usuário.",
                    statusCode: StatusCodes.Status401Unauthorized);
            }

            var result = await orders.Register(request, createdById.Value);
            if (result.Order is null)
            {
                return Problem(
                    title: "Não foi possível registrar a produção",
                    detail: result.Error,
                    statusCode: StatusCodes.Status400BadRequest);
            }

            return Created($"/api/production-orders/{result.Order.Id}", result.Order);
        }

        [HttpPut("{id:long}/actual-loss")]
        public async Task<ActionResult<ProductionOrderResponse>> RecordActualLoss(long id, ActualLossRequest request)
        {
            var result = await orders.RecordActualLoss(id, request.ActualLossQuantity);
            if (result.Order is null)
            {
                return Problem(
                    title: "Não foi possível gravar a perda real",
                    detail: result.Error,
                    statusCode: StatusCodes.Status400BadRequest);
            }

            return Ok(result.Order);
        }

        private long? CurrentUserId()
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return long.TryParse(value, out var id) ? id : null;
        }
    }
}