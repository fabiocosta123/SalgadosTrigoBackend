using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalgadosTrigo.Api.Authorization;
using SalgadosTrigo.Api.Contracts.Reports;
using SalgadosTrigo.Api.Services.Reports;

namespace SalgadosTrigo.Api.Controllers.Reports
{
    [ApiController]
    [Authorize(Policy = RolePolicies.Finance)]
    [Route("api/daily-board")]
    public class DailyBoardController(DailyBoardService board) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<DailyBoardResponse>> Find(DateOnly date)
        {
            if (date == default)
            {
                return Problem(
                    title: "Não foi possível consultar o painel",
                    detail: "Informe a data.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            return Ok(await board.Find(date));
        }
    }
}
