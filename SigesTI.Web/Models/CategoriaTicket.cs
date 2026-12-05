using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.RegularExpressions;

namespace SigesTI.Web.Models
{
    // Categoría que se elige al registrar un ticket. Se agregan desde el mismo ticket
    // y se administran desde el botón "Categorías" de Control de acceso.
    // El ticket guarda el nombre, igual que con los sistemas.
    [Table("CategoriasTicket")]
    public class CategoriaTicket
    {
        [Key]
        public int IdCategoria { get; set; }

        [Required]
        [StringLength(100)]
        public string Nombre { get; set; } = string.Empty;

        // deshabilitada ya no se puede elegir, pero sigue en los tickets que la tienen
        public bool Activo { get; set; } = true;

        // sin espacios al inicio, al final ni dobles: "  Error   de red " -> "Error de red"
        public static string Normalizar(string? nombre) =>
            Regex.Replace((nombre ?? "").Trim(), @"\s+", " ");
    }
}
