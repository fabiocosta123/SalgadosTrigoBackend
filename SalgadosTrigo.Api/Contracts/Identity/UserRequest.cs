using System.ComponentModel.DataAnnotations;

namespace SalgadosTrigo.Api.Contracts.Identity
{
    public class UserRequest
    {
        [StringLength(160)]
        public required string Name { get; set; }

        [StringLength(180)]
        public required string Email { get; set; }

        public long RoleId { get; set; }

        public required string Password { get; set; }
    }
}
