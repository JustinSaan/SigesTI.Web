using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SigesTI.Web.Models
{
    public class ProgramacionRespaldo
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int EquipoRespaldoId { get; set; }

        [ForeignKey("EquipoRespaldoId")]
        public virtual EquipoRespaldo? EquipoRespaldo { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime FechaProgramada { get; set; }

        [Required]
        [StringLength(20)]
        public string Estado { get; set; } = "Pendiente"; // Pendiente, Realizado, En Curso

        [StringLength(500)]
        public string? Observaciones { get; set; }

        public DateTime? FechaCompletado { get; set; }

        // Quién tenía el equipo cuando tocó este respaldo; vacío = quien lo tiene ahora.
        // Se llenan al cambiar de ejecutivo (EquipoRespaldo.CambiarEjecutivo)
        public int? PersonalHistoricoId { get; set; }

        [StringLength(255)]
        public string? EjecutivoHistorico { get; set; }

        [StringLength(100)]
        public string? AreaHistorica { get; set; }

        public bool EsAnteriorA(DateTime desde)
        {
            var fecha = FechaProgramada.Date;

            if (Estado == "Realizado")
            {
                // uno adelantado cuenta desde el día en que se hizo
                if (FechaCompletado.HasValue && FechaCompletado.Value.Date < fecha) fecha = FechaCompletado.Value.Date;

                // el que ya se hizo hoy es de quien tenía el equipo
                if (fecha == desde.Date && fecha == DateTime.Today) return true;
            }

            return fecha < desde.Date;
        }

        public void QuitarHistorico()
        {
            PersonalHistoricoId = null;
            EjecutivoHistorico = null;
            AreaHistorica = null;
        }
    }
}