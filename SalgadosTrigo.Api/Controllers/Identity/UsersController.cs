using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalgadosTrigo.Api.Authorization;
using SalgadosTrigo.Api.Contracts.Identity;
using SalgadosTrigo.Api.Services.Identity;

namespace SalgadosTrigo.Api.Controllers.Identity
{
    [ApiController]
    [Authorize(Policy = RolePolicies.Users)]
    [Route("api/users")]
    public class UsersController(UserService users) : ControllerBase
    {
        [HttpPost]
        public async Task<ActionResult<UserResponse>> Create(UserRequest request)
        {
            var result = await users.Register(request);
            if (result.User is null)
            {
                var status = result.Error == UserService.DuplicateEmailMessage
                    ? StatusCodes.Status409Conflict
                    : StatusCodes.Status400BadRequest;

                return Problem(
                    title: "Não foi possível cadastrar o usuário",
                    detail: result.Error,
                    statusCode: status);
            }

            return Created($"/api/users/{result.User.Id}", result.User);
        }

        [HttpPost("{id:long}/deactivate")]
        public async Task<ActionResult<UserResponse>> Deactivate(long id)
        {
            var result = await users.Deactivate(id);
            if (result.User is null)
            {
                return Problem(
                    title: "Não foi possível desativar o usuário",
                    detail: result.Error,
                    statusCode: StatusCodes.Status400BadRequest);
            }

            return Ok(result.User);
        }
    }
}
