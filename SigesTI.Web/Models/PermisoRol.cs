using SigesTI.Web.Seguridad;
using System.ComponentModel.DataAnnotations;

namespace SigesTI.Web.Models
{
    public class PermisoRol
    {
        [Key]
        public int IdPermisoRol { get; set; }

        [Required]
        [StringLength(20)]
        public string Rol { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string Modulo { get; set; } = string.Empty;

        public bool PuedeVer { get; set; }

        public bool PuedeCrear { get; set; }

        public bool PuedeEditar { get; set; }

        public bool PuedeEliminar { get; set; }

        public bool PuedeExportar { get; set; }

        public bool Permite(Accion accion)
        {
            return accion switch
            {
                Accion.Ver => PuedeVer,
                Accion.Crear => PuedeCrear,
                Accion.Editar => PuedeEditar,
                Accion.Eliminar => PuedeEliminar,
                Accion.Exportar => PuedeExportar,
                _ => false
            };
        }
    }
}
