using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SigesTI.Web.Data;
using SigesTI.Web.Seguridad;

namespace SigesTI.Web.Pages.Personal
{
    [Modulo(Modulos.Personal)]
    public class AdministracionPersonalModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly PermisosService _permisos;

        private static readonly string[] AreasBase =
        {
            "Dirección General", "Sistemas", "Desarrollo", "Ventas",
            "Administración", "Soporte Técnico", "Consultoría", "Cobranza"
        };

        public AdministracionPersonalModel(ApplicationDbContext context, PermisosService permisos)
        {
            _context = context;
            _permisos = permisos;
        }

        public List<Models.Personal> ListaPersonal { get; set; } = new();
        public List<string> Areas { get; set; } = new();
        public Dictionary<int, Models.UsuarioSistema> Usuarios { get; set; } = new();

        public async Task OnGetAsync()
        {
            ListaPersonal = await _context.Personal
                .AsNoTracking()
                .Where(p => !p.Eliminado)
                .OrderBy(p => p.Orden)
                .ToListAsync();

            Usuarios = await _context.UsuariosSistema
                .AsNoTracking()
                .ToDictionaryAsync(u => u.IdUsuario);

            Areas = AreasBase
                .Union(ListaPersonal.Select(p => p.Area).Where(a => !string.IsNullOrWhiteSpace(a)))
                .ToList();
        }

        // Id = 0 registra, Id > 0 actualiza
        public async Task<IActionResult> OnPostGuardarAsync([FromBody] PersonalDTO dto)
        {
            if (dto == null)
            {
                return new JsonResult(new { success = false, message = "Datos inválidos." });
            }

            var accion = dto.Id == 0 ? Accion.Crear : Accion.Editar;
            if (!await _permisos.PuedeAsync(Modulos.Personal, accion))
            {
                return PermisosFilter.RespuestaSinPermiso(HttpContext);
            }

            dto.Nombre = dto.Nombre?.Trim() ?? "";
            dto.Area = dto.Area?.Trim() ?? "";
            dto.Puesto = dto.Puesto?.Trim() ?? "";
            dto.Correo = dto.Correo?.Trim().ToLower() ?? "";

            if (dto.Nombre == "" || dto.Area == "" || dto.Puesto == "" || dto.Correo == "")
            {
                return new JsonResult(new { success = false, message = "Nombre, área, puesto y correo son obligatorios." });
            }

            if (!new EmailAddressAttribute().IsValid(dto.Correo))
            {
                return new JsonResult(new { success = false, message = "El correo electrónico no es válido." });
            }

            // necesita usuario para que le llegue la notificacion
            if (dto.PuedeAutorizar && !dto.IdUsuario.HasValue)
            {
                return new JsonResult(new { success = false, message = "Para que pueda autorizar solicitudes, liga primero su usuario del sistema." });
            }

            if (dto.IdUsuario.HasValue)
            {
                if (!await _context.UsuariosSistema.AnyAsync(u => u.IdUsuario == dto.IdUsuario))
                {
                    return new JsonResult(new { success = false, message = "El usuario del sistema ya no existe." });
                }

                var ligadoA = await _context.Personal
                    .Where(p => p.IdUsuario == dto.IdUsuario && p.Id != dto.Id && !p.Eliminado)
                    .Select(p => p.Nombre)
                    .FirstOrDefaultAsync();

                if (ligadoA != null)
                {
                    return new JsonResult(new { success = false, message = $"Ese usuario ya está ligado a {ligadoA}." });
                }
            }

            Models.Personal? persona;

            if (dto.Id == 0)
            {
                int maxOrden = await _context.Personal.MaxAsync(p => (int?)p.Orden) ?? 0;
                persona = new Models.Personal { Orden = maxOrden + 1 };
                _context.Personal.Add(persona);
            }
            else
            {
                persona = await _context.Personal.FindAsync(dto.Id);
                if (persona == null || persona.Eliminado)
                {
                    return new JsonResult(new { success = false, message = "La persona ya no existe." });
                }
            }

            // solo un responsable por area
            if (dto.EsResponsable)
            {
                var responsablesAnteriores = await _context.Personal
                    .Where(p => p.Area == dto.Area && p.EsResponsable && p.Id != dto.Id && !p.Eliminado)
                    .ToListAsync();

                foreach (var r in responsablesAnteriores)
                {
                    r.EsResponsable = false;
                }
            }

            persona.Nombre = dto.Nombre;
            persona.Area = dto.Area;
            persona.Puesto = dto.Puesto;
            persona.Correo = dto.Correo;
            persona.Activo = dto.Activo;
            persona.EsResponsable = dto.EsResponsable;
            persona.IdUsuario = dto.IdUsuario;
            persona.PuedeAutorizar = dto.PuedeAutorizar;

            await _context.SaveChangesAsync();
            return new JsonResult(new { success = true });
        }

        // No se borra el registro: se oculta para que su nombre siga en lo que ya hizo
        [Permiso(Accion.Eliminar)]
        public async Task<IActionResult> OnPostEliminarAsync(int id)
        {
            var persona = await _context.Personal.FindAsync(id);
            if (persona == null || persona.Eliminado)
            {
                return new JsonResult(new { success = false, message = "La persona ya no existe." });
            }

            string? pendientes = await DescribirPendientesAsync(persona);
            if (pendientes != null)
            {
                return new JsonResult(new
                {
                    success = false,
                    message = $"Todavía tiene pendientes: {pendientes}. Termínalos o asígnalos a otra persona y vuelve a intentarlo."
                });
            }

            // sus equipos quedan sin ejecutivo; los respaldos anteriores conservan su nombre
            var equipos = await _context.EquiposRespaldo
                .Include(e => e.Personal)
                .Include(e => e.Programaciones)
                .Where(e => e.PersonalId == id)
                .ToListAsync();

            foreach (var equipo in equipos)
            {
                if (string.IsNullOrEmpty(equipo.Area)) equipo.Area = persona.Area;
                equipo.CambiarEjecutivo(null, null, DateTime.Today);
            }

            if (persona.EsResponsable)
            {
                await ConservarResponsableAsync(persona);
            }

            persona.Eliminado = true;
            persona.FechaEliminado = DateTime.Now;
            persona.Activo = false;
            persona.PuedeAutorizar = false;
            persona.IdUsuario = null;

            await _context.SaveChangesAsync();
            return new JsonResult(new { success = true });
        }

        // Solo cuenta lo que sigue abierto; lo terminado es historial y no impide eliminar
        private async Task<string?> DescribirPendientesAsync(Models.Personal persona)
        {
            var tareas = await _context.TareasProgramadas
                .Where(t => t.PersonaAsignadaId == persona.Id && t.Estatus != "Resuelta")
                .OrderBy(t => t.Id)
                .Select(t => t.Tarea)
                .ToListAsync();

            var folios = await _context.Solicitudes
                .Where(s => s.Estatus != Models.EstatusSolicitud.Resuelto &&
                            (s.IdPersonal == persona.Id ||
                             s.EjecutivoAsignado == persona.Nombre ||
                             (s.Estatus == Models.EstatusSolicitud.PorAutorizar && s.AutorizaAdmin == persona.Nombre)))
                .OrderBy(s => s.IdSolicitud)
                .Select(s => s.IdSolicitud)
                .ToListAsync();

            var partes = new List<string>();

            if (tareas.Count > 0)
            {
                partes.Add((tareas.Count == 1 ? "1 tarea sin resolver" : $"{tareas.Count} tareas sin resolver") +
                           $" ({string.Join(", ", tareas.Take(3))}{(tareas.Count > 3 ? "…" : "")})");
            }

            if (folios.Count > 0)
            {
                partes.Add((folios.Count == 1 ? "1 solicitud sin resolver" : $"{folios.Count} solicitudes sin resolver") +
                           $" ({string.Join(", ", folios.Take(5).Select(f => $"#{f:D4}"))}{(folios.Count > 5 ? "…" : "")})");
            }

            return partes.Count > 0 ? string.Join(" y ", partes) : null;
        }

        // Las solicitudes que ya firmó o que se resolvieron con esta persona como responsable del área
        // conservan su nombre en el formato; las demás toman al nuevo responsable
        private async Task ConservarResponsableAsync(Models.Personal persona)
        {
            var solicitudes = await _context.Solicitudes
                .Where(s => s.Personal != null && s.Personal.Area == persona.Area)
                .ToListAsync();

            foreach (var s in solicitudes)
            {
                bool cerrada = s.FirmaResponsable != null || s.Estatus == Models.EstatusSolicitud.Resuelto;

                if (!cerrada)
                {
                    if (s.ResponsableArea == persona.Nombre) s.ResponsableArea = null;
                    continue;
                }

                // si ya guarda a otro responsable eliminado, ese es el que estaba entonces
                if (!await NotificacionesService.FueResponsableEliminado(_context, s.ResponsableArea, persona.Area))
                {
                    s.ResponsableArea = persona.Nombre;
                }
            }
        }

        [Permiso(Accion.Editar)]
        public async Task<IActionResult> OnPostGuardarOrdenAsync([FromBody] List<int> idsOrdenados)
        {
            if (idsOrdenados == null || idsOrdenados.Count == 0)
            {
                return new JsonResult(new { success = false, message = "Lista de IDs vacía." });
            }

            var personas = await _context.Personal
                .Where(p => idsOrdenados.Contains(p.Id))
                .ToListAsync();

            foreach (var persona in personas)
            {
                persona.Orden = idsOrdenados.IndexOf(persona.Id) + 1;
            }

            await _context.SaveChangesAsync();
            return new JsonResult(new { success = true });
        }

        // mismos colores que Plan de Respaldos
        public static string ClaseArea(string? area)
        {
            string a = (area ?? "").ToLower();

            if (a.Contains("direcc")) return "area-direccion-general";
            if (a.Contains("ventas")) return "area-ventas";
            if (a.Contains("cobranza")) return "area-cobranza";
            if (a.Contains("consultor")) return "area-consultoria";
            if (a.Contains("desarrollo")) return "area-desarrollo";
            if (a.Contains("sistemas") || a == "ti") return "area-sistemas";
            if (a.Contains("soporte")) return "area-soporte";
            if (a.Contains("admin") || a.Contains("capital")) return "area-administracion";
            if (a.Contains("conta") || a.Contains("finanz")) return "area-contabilidad";
            return "area-general";
        }
    }

    public class PersonalDTO
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Area { get; set; } = string.Empty;
        public string Puesto { get; set; } = string.Empty;
        public string Correo { get; set; } = string.Empty;
        public bool Activo { get; set; }
        public bool EsResponsable { get; set; }
        public int? IdUsuario { get; set; }
        public bool PuedeAutorizar { get; set; }
    }
}
