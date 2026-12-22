namespace SalgadosTrigo.Api.Contracts.Identity
{
    public class UserResponse
    {
        public long Id { get; set; }

        public required string Name { get; set; }

        public required string Email { get; set; }

        public long RoleId { get; set; }

        public bool IsActive { get; set; }
    }
}
