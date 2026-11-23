using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SigesTI.Web.Models
{
    // Gráfica extra de Indicadores armada por el usuario: de qué módulo salen los datos,
    // por qué campo se agrupan, un filtro opcional y si está activa (Scripts/GraficasPersonalizadas.sql)
    [Table("GraficasPersonalizadas")]
    public class GraficaPersonalizada
    {
        [Key]
        public int IdGrafica { get; set; }

        [Required]
        [StringLength(100)]
        public string Titulo { get; set; } = string.Empty;

        [Required]
        [StringLength(30)]
        public string Fuente { get; set; } = string.Empty;

        [Required]
        [StringLength(30)]
        public string AgruparPor { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string TipoGrafica { get; set; } = "Barras";

        // cuantas partes se muestran, las demas se juntan en "Otros"
        public int Maximo { get; set; } = 10;

        [StringLength(30)]
        public string? FiltroCampo { get; set; }

        [StringLength(10)]
        public string? FiltroOperador { get; set; }

        [StringLength(150)]
        public string? FiltroValor { get; set; }

        public bool Activa { get; set; } = true;

        public int Orden { get; set; }

        public DateTime FechaCreacion { get; set; } = DateTime.Now;
    }
}
