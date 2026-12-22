using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SalgadosTrigo.Api.Authorization;
using SalgadosTrigo.Api.Contracts.Identity;
using SalgadosTrigo.Api.Controllers.Identity;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Identity;
using SalgadosTrigo.Api.Services.Identity;

namespace SalgadosTrigo.Api.Tests.Identity;

public class UserServiceTests
{
    private readonly IAuthorizationService _authorization = BuildAuthorization();

    [Fact]
    public async Task Register_stores_hash_and_response_omits_the_typed_password()
    {
        var (service, db, hasher) = await CreateService();

        var result = await service.Register(new UserRequest
        {
            Name = "Caio",
            Email = "caio@salgados.com",
            RoleId = 4,
            Password = "senha-nova"
        });

        Assert.NotNull(result.User);
        Assert.Equal("Caio", result.User.Name);
        Assert.Null(typeof(UserResponse).GetProperty("Password"));
        Assert.Null(typeof(UserResponse).GetProperty("PasswordHash"));
        var stored = await db.Users.SingleAsync(user => user.Email == "caio@salgados.com");
        Assert.NotEqual("senha-nova", stored.PasswordHash);
        Assert.Equal(PasswordVerificationResult.Success, hasher.VerifyHashedPassword(stored, stored.PasswordHash, "senha-nova"));
    }

    [Fact]
    public async Task Duplicate_email_is_refused()
    {
        var (service, db, _) = await CreateService();

        var result = await service.Register(new UserRequest
        {
            Name = "Ana 2",
            Email = "ana@salgados.com",
            RoleId = 4,
            Password = "outra-senha"
        });

        Assert.Null(result.User);
        Assert.Equal(UserService.DuplicateEmailMessage, result.Error);
        Assert.Equal(2, await db.Users.CountAsync());
    }

    [Fact]
    public async Task Deactivated_user_cannot_log_in()
    {
        var (service, db, hasher) = await CreateService();
        var created = await service.Register(new UserRequest
        {
            Name = "Caio",
            Email = "caio@salgados.com",
            RoleId = 4,
            Password = "senha-nova"
        });

        var deactivated = await service.Deactivate(created.User!.Id);
        var session = await new LoginService(db, hasher).Authenticate(new LoginRequest
        {
            Email = "caio@salgados.com",
            Password = "senha-nova"
        });

        Assert.False(deactivated.User!.IsActive);
        Assert.False((await db.Users.SingleAsync(user => user.Id == created.User.Id)).IsActive);
        Assert.Null(session);
    }

    [Fact]
    public void Birth_date_is_not_accepted()
    {
        Assert.Null(typeof(UserRequest).GetProperty("BirthDate"));
        Assert.Null(typeof(User).GetProperty("BirthDate"));
    }

    [Fact]
    public async Task Non_administrator_is_refused()
    {
        Assert.False((await _authorization.AuthorizeAsync(UserWithRole("vendedor"), RolePolicies.Users)).Succeeded);
        Assert.False((await _authorization.AuthorizeAsync(UserWithRole("gerente"), RolePolicies.Users)).Succeeded);
        Assert.True((await _authorization.AuthorizeAsync(UserWithRole("administrador"), RolePolicies.Users)).Succeeded);
        Assert.Equal(RolePolicies.Users, ControllerPolicy());
    }

    private static async Task<(UserService Service, AppDbContext Db, PasswordHasher<User> Hasher)> CreateService()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        var hasher = new PasswordHasher<User>();
        db.Roles.AddRange(
            new Role { Id = 1, Code = "administrador", Name = "Administrador" },
            new Role { Id = 4, Code = "vendedor", Name = "Vendedor" });
        var admin = new User
        {
            Id = 1,
            Name = "Admin",
            Email = "admin@salgados.com",
            PasswordHash = "temporario",
            RoleId = 1,
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow
        };
        admin.PasswordHash = hasher.HashPassword(admin, "admin-senha");
        var seller = new User
        {
            Id = 4,
            Name = "Ana",
            Email = "ana@salgados.com",
            PasswordHash = "temporario",
            RoleId = 4,
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow
        };
        seller.PasswordHash = hasher.HashPassword(seller, "senha-correta");
        db.Users.AddRange(admin, seller);
        await db.SaveChangesAsync();
        return (new UserService(db, hasher), db, hasher);
    }

    private static string? ControllerPolicy()
    {
        return typeof(UsersController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .Cast<AuthorizeAttribute>()
            .Single()
            .Policy;
    }

    private static ClaimsPrincipal UserWithRole(string roleCode)
    {
        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.Role, roleCode)],
            authenticationType: "test");

        return new ClaimsPrincipal(identity);
    }

    private static IAuthorizationService BuildAuthorization()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthorization(options => options.AddRolePolicies());

        return services.BuildServiceProvider().GetRequiredService<IAuthorizationService>();
    }
}
