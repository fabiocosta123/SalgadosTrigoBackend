using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalgadosTrigo.Api.Authorization;
using SalgadosTrigo.Api.Contracts.Finance;
using SalgadosTrigo.Api.Services.Finance;

namespace SalgadosTrigo.Api.Controllers.Finance
{
    [ApiController]
    [Authorize(Policy = RolePolicies.PaymentTerms)]
    [Route("api/payment-term-rules")]
    public class PaymentTermRulesController(PaymentTermRuleService rules) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<PaymentTermRuleResponse>>> List()
        {
            return Ok(await rules.List());
        }

        [HttpPut("{id:long}")]
        public async Task<ActionResult<PaymentTermRuleResponse>> Update(long id, PaymentTermRuleRequest request)
        {
            var result = await rules.Update(id, request);
            if (result.Rule is null)
            {
                return Problem(
                    title: "Não foi possível alterar a faixa",
                    detail: result.Error,
                    statusCode: result.Error == "Faixa não encontrada."
                        ? StatusCodes.Status404NotFound
                        : StatusCodes.Status400BadRequest);
            }

            return Ok(result.Rule);
        }
    }
}