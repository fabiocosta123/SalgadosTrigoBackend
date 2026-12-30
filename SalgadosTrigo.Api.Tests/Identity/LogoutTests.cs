using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SalgadosTrigo.Api.Controllers.Identity;

namespace SalgadosTrigo.Api.Tests.Identity;

public class LogoutTests
{
    [Fact]
    public void Logout_requires_authentication_and_posts_to_api_logout()
    {
        var authorize = typeof(LogoutController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .Cast<AuthorizeAttribute>()
            .Single();
        var route = typeof(LogoutController)
            .GetCustomAttributes(typeof(RouteAttribute), inherit: true)
            .Cast<RouteAttribute>()
            .Single();
        var action = typeof(LogoutController).GetMethod(nameof(LogoutController.Logout));

        Assert.Null(authorize.Policy);
        Assert.Null(authorize.Roles);
        Assert.Equal("api/logout", route.Template);
        Assert.NotNull(action);
        Assert.NotNull(action.GetCustomAttributes(typeof(HttpPostAttribute), inherit: true).Single());
    }
}
