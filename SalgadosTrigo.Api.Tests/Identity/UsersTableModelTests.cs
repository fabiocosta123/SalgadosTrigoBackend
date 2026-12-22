using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Identity;

namespace SalgadosTrigo.Api.Tests.Identity;

public class UsersTableModelTests
{
    private readonly IEntityType _user;

    public UsersTableModelTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=salgadostrigo_model;Username=model;Password=model")
            .Options;

        using var context = new AppDbContext(options);
        _user = context.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(User))!;
    }

    [Fact]
    public void Users_keep_the_existing_columns_and_password_hash_only()
    {
        var columns = _user.GetProperties().Select(property => property.Name).OrderBy(name => name).ToArray();

        Assert.Equal("users", _user.GetTableName());
        Assert.Equal(
            new[] { "CreatedAt", "Email", "Id", "IsActive", "Name", "PasswordHash", "RoleId" },
            columns);
        Assert.Null(_user.FindProperty("Password"));
        Assert.Null(_user.FindProperty("BirthDate"));
        Assert.Equal(500, _user.FindProperty(nameof(User.PasswordHash))!.GetMaxLength());
    }
}
