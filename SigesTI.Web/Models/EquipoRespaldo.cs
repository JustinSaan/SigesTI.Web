using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SigesTI.Web.Models
{
    public class EquipoRespaldo
    {
        [Key]
        public int Id { get; set; }

        [StringLength(100)]
        public string? Area { get; set; } // Propiedad agregada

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

        /*
         * Asigna el equipo a otra persona a partir de una fecha.
         * Los respaldos anteriores a esa fecha se quedan con el nombre de quien lo tenía.
         * Necesita Personal y Programaciones cargados.
         */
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
}