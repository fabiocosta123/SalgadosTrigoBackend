using System.ComponentModel.DataAnnotations;

namespace SalgadosTrigo.Api.Contracts.Catalog
{
    public class ProspectCustomerRequest
    {
        [Required(ErrorMessage = "Informe o nome do cliente.")]
        [StringLength(160)]
        public required string Name { get; set; }

        [Required(ErrorMessage = "Informe o telefone do cliente.")]
        [StringLength(20)]
        public required string Phone { get; set; }

        [Required(ErrorMessage = "Informe o segmento: atacado ou varejo.")]
        [StringLength(20)]
        public required string Segment { get; set; }
    }
}