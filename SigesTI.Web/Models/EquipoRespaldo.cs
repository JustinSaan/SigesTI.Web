using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SigesTI.Web.Models
{
    public class EquipoRespaldo
    {
        [Key]
        public int Id { get; set; }

        [StringLength(100)]
        public string? Area { get; set; }

        public int? PersonalId { get; set; }

        [ForeignKey("PersonalId")]
        public virtual Personal? Personal { get; set; }

        // Nombre escrito a mano cuando el ejecutivo no está en la tabla Personal (no se guarda en Personal)
        [StringLength(150)]
        public string? EjecutivoManual { get; set; }

        [Required]
        [StringLength(100)]
        public string Hostname { get; set; } = string.Empty;

        [Required]
        [StringLength(45)]
        public string DireccionIP { get; set; } = string.Empty;

        public bool Activo { get; set; } = true;

        public int Orden { get; set; } = 0;

        public DateTime FechaCreacion { get; set; } = DateTime.Now;

        public virtual ICollection<ProgramacionRespaldo> Programaciones { get; set; } = new List<ProgramacionRespaldo>();

        public const string SinEjecutivo = "Sin Ejecutivo Asignado";

        // primero el de la tabla Personal, si no el escrito a mano
        [NotMapped]
        public string NombreEjecutivo =>
            Personal != null ? Personal.Nombre
            : !string.IsNullOrWhiteSpace(EjecutivoManual) ? EjecutivoManual
            : SinEjecutivo;

        [NotMapped]
        public string NombreArea => !string.IsNullOrEmpty(Area) ? Area : (Personal?.Area ?? "Sin Área / General");

        // los respaldos anteriores a "desde" se quedan con el nombre de quien tenia el equipo.
        // necesita Personal y Programaciones cargados
        public void CambiarEjecutivo(int? personalId, string? ejecutivoManual, DateTime desde)
        {
            if (personalId == PersonalId && (ejecutivoManual ?? "") == (EjecutivoManual ?? "")) return;

            foreach (var p in Programaciones)
            {
                if (p.EsAnteriorA(desde))
                {
                    p.EjecutivoHistorico ??= NombreEjecutivo;
                    p.AreaHistorica ??= NombreArea;
                    p.PersonalHistoricoId ??= PersonalId;
                }
                else
                {
                    p.QuitarHistorico();
                }
            }

            PersonalId = personalId;
            EjecutivoManual = ejecutivoManual;
        }
    }

    public class ProgramacionRespaldo
    {
        [Key]
        public int Id { get; set; }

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
