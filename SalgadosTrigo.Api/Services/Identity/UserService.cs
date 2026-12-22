using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SalgadosTrigo.Api.Contracts.Identity;
using SalgadosTrigo.Api.Data;
using SalgadosTrigo.Api.Entities.Identity;

namespace SalgadosTrigo.Api.Services.Identity
{
    public class UserService(AppDbContext db, IPasswordHasher<User> hasher)
    {
        public const string DuplicateEmailMessage = "E-mail já cadastrado.";

        public async Task<UserRegistration> Register(UserRequest request)
        {
            var name = request.Name.Trim();
            var email = request.Email.Trim();
            var password = request.Password;

            if (name.Length == 0)
            {
                return UserRegistration.Rejected("Informe o nome.");
            }

            if (email.Length == 0)
            {
                return UserRegistration.Rejected("Informe o e-mail.");
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                return UserRegistration.Rejected("Informe a senha.");
            }

            var roleExists = await db.Roles.AnyAsync(role => role.Id == request.RoleId);
            if (!roleExists)
            {
                return UserRegistration.Rejected("Papel não encontrado.");
            }

            if (await db.Users.AnyAsync(user => user.Email == email))
            {
                return UserRegistration.Rejected(DuplicateEmailMessage);
            }

            var user = new User
            {
                Name = name,
                Email = email,
                PasswordHash = "temporario",
                RoleId = request.RoleId,
                IsActive = true,
                CreatedAt = DateTimeOffset.UtcNow
            };
            user.PasswordHash = hasher.HashPassword(user, password);
            db.Users.Add(user);
            await db.SaveChangesAsync();

            return UserRegistration.Saved(ToResponse(user));
        }

        public async Task<UserRegistration> Deactivate(long id)
        {
            var user = await db.Users.SingleOrDefaultAsync(item => item.Id == id);
            if (user is null)
            {
                return UserRegistration.Rejected("Usuário não encontrado.");
            }

            user.IsActive = false;
            await db.SaveChangesAsync();
            return UserRegistration.Saved(ToResponse(user));
        }

        private static UserResponse ToResponse(User user)
        {
            return new UserResponse
            {
                Id = user.Id,
                Name = user.Name,
                Email = user.Email,
                RoleId = user.RoleId,
                IsActive = user.IsActive
            };
        }
    }

    public class UserRegistration
    {
        public UserResponse? User { get; init; }

        public string? Error { get; init; }

        public static UserRegistration Saved(UserResponse user)
        {
            return new UserRegistration { User = user };
        }

        public static UserRegistration Rejected(string error)
        {
            return new UserRegistration { Error = error };
        }
    }
}
