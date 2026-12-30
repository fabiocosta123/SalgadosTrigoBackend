using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalgadosTrigo.Api.Contracts.Sales;
using SalgadosTrigo.Api.Services.Sales;

namespace SalgadosTrigo.Api.Controllers.Sales
{
    [ApiController]
    [Authorize]
    [Route("api/orders")]
    public class OrdersController(OrderService orders) : ControllerBase
    {
        [HttpGet("mine")]
        public async Task<ActionResult<IReadOnlyList<OrderResponse>>> Mine(DateOnly date)
        {
            var sellerId = CurrentUserId();
            if (sellerId is null)
            {
                return Problem(
                    title: "Não foi possível consultar os pedidos",
                    detail: "Sessão sem usuário.",
                    statusCode: StatusCodes.Status401Unauthorized);
            }

            if (date == default)
            {
                return Problem(
                    title: "Não foi possível consultar os pedidos",
                    detail: "Informe a data.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            return Ok(await orders.ListMine(sellerId.Value, date));
        }

        [HttpPost]
        public async Task<ActionResult<OrderResponse>> Create(OrderRequest request)
        {
            var sellerId = CurrentUserId();
            if (sellerId is null)
            {
                return Problem(
                    title: "Não foi possível registrar o pedido",
                    detail: "Sessão sem usuário.",
                    statusCode: StatusCodes.Status401Unauthorized);
            }

            var result = await orders.Register(request, sellerId.Value);
            if (result.Order is null)
            {
                return Problem(
                    title: "Não foi possível registrar o pedido",
                    detail: result.Error,
                    statusCode: StatusCodes.Status400BadRequest);
            }

            return Created($"/api/orders/{result.Order.Id}", result.Order);
        }

        [HttpPost("{id:long}/confirm")]
        public async Task<ActionResult<OrderResponse>> Confirm(long id)
        {
            var userId = CurrentUserId();
            if (userId is null)
            {
                return Problem(
                    title: "Não foi possível confirmar o pedido",
                    detail: "Sessão sem usuário.",
                    statusCode: StatusCodes.Status401Unauthorized);
            }

            var result = await orders.Confirm(id, userId.Value, CurrentRole());
            if (result.Order is null)
            {
                return Problem(
                    title: "Não foi possível confirmar o pedido",
                    detail: result.Error,
                    statusCode: result.IsForbidden
                        ? StatusCodes.Status403Forbidden
                        : StatusCodes.Status400BadRequest);
            }

            return Ok(result.Order);
        }

        [HttpPost("{id:long}/cancel")]
        public async Task<ActionResult<OrderResponse>> Cancel(long id)
        {
            var userId = CurrentUserId();
            if (userId is null)
            {
                return Problem(
                    title: "Não foi possível cancelar o pedido",
                    detail: "Sessão sem usuário.",
                    statusCode: StatusCodes.Status401Unauthorized);
            }

            var result = await orders.Cancel(id, userId.Value, CurrentRole());
            if (result.Order is null)
            {
                return Problem(
                    title: "Não foi possível cancelar o pedido",
                    detail: result.Error,
                    statusCode: result.IsForbidden
                        ? StatusCodes.Status403Forbidden
                        : StatusCodes.Status400BadRequest);
            }

            return Ok(result.Order);
        }

        private long? CurrentUserId()
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return long.TryParse(value, out var id) ? id : null;
        }

        private string CurrentRole()
        {
            return User.FindFirstValue(ClaimTypes.Role) ?? "";
        }
    }
}