using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalgadosTrigo.Api.Contracts.Finance;
using SalgadosTrigo.Api.Services.Finance;

namespace SalgadosTrigo.Api.Controllers.Finance
{
    [ApiController]
    [Authorize]
    [Route("api/receivables")]
    public class ReceivablesController(ReceivableService receivables) : ControllerBase
    {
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