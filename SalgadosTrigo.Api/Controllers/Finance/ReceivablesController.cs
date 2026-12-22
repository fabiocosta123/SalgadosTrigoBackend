using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalgadosTrigo.Api.Authorization;
using SalgadosTrigo.Api.Contracts.Finance;
using SalgadosTrigo.Api.Services.Finance;

namespace SalgadosTrigo.Api.Controllers.Finance
{
    [ApiController]
    [Authorize]
    [Route("api/receivables")]
    public class ReceivablesController(ReceivableService receivables) : ControllerBase
    {
        [HttpGet]
        [Authorize(Policy = RolePolicies.Finance)]
        public async Task<ActionResult<IReadOnlyList<ReceivableResponse>>> List()
        {
            return Ok(await receivables.List(DateOnly.FromDateTime(DateTime.UtcNow)));
        }

        [HttpGet("export")]
        [Authorize(Policy = RolePolicies.Finance)]
        public async Task<IActionResult> Export()
        {
            var csv = await receivables.Export(DateOnly.FromDateTime(DateTime.UtcNow));
            return File(System.Text.Encoding.UTF8.GetBytes(csv), "text/csv", "receivables.csv");
        }

        [HttpPost("{id:long}/payment")]
        [Authorize(Policy = RolePolicies.Finance)]
        public async Task<ActionResult<ReceivableResponse>> Pay(long id, ReceivablePaymentRequest request)
        {
            var result = await receivables.Pay(id, request);
            if (result.Receivable is null)
            {
                return Problem(
                    title: "Não foi possível registrar o pagamento",
                    detail: result.Error,
                    statusCode: StatusCodes.Status400BadRequest);
            }

            return Ok(result.Receivable);
        }

        [HttpPost("due-date")]
        public async Task<ActionResult<DueDateResponse>> DueDate(DueDateRequest request)
        {
            if (request.Amount < 0)
            {
                return Problem(
                    title: "Não foi possível calcular o vencimento",
                    detail: "Informe o valor.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            var preview = await receivables.Preview(request);
            if (preview is null)
            {
                return Problem(
                    title: "Não foi possível calcular o vencimento",
                    detail: "Não há faixa de boleto para este valor.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            return Ok(preview);
        }
    }
}