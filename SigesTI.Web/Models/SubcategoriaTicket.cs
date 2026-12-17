using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SigesTI.Web.Models
{
    // Subcategoría de una categoría de ticket. El ticket guarda el nombre.
    [Table("SubcategoriasTicket")]
    public class SubcategoriaTicket
    {
        [Key]
        public int IdSubcategoria { get; set; }

        public int IdCategoria { get; set; }

        [Required]
        [StringLength(100)]
        public string Nombre { get; set; } = string.Empty;

        // deshabilitada ya no se puede elegir, pero sigue en los tickets que la tienen
        public bool Activo { get; set; } = true;
    }
}
