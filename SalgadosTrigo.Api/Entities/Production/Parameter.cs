using System.ComponentModel.DataAnnotations;

namespace SalgadosTrigo.Api.Entities.Production
{
    public class Parameter
    {
        [StringLength(60)]
        public required string Key { get; set; }
        [StringLength(40)]
        public required string Value { get; set; }
        public long? UpdatedById { get; set; }
        public DateTimeOffset UpdatedAt { get; set; }
    }
}