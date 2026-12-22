using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SigesTI.Web.Data;
using SigesTI.Web.Seguridad;
using SigesTI.Web.Models;
using System.Text.Json;

namespace SigesTI.Web.Pages.Actividades
{
    [Modulo(Modulos.TareasGenerales)]
    public class TareasProgramadasModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly PermisosService _permisos;

        public TareasProgramadasModel(ApplicationDbContext context, PermisosService permisos)
        {
            _context = context;
            _permisos = permisos;
        }

        public List<TareaProgramada> ListaTareas { get; set; } = new();
        public SelectList SelectTipos { get; set; } = default!;
        public SelectList SelectUsuarios { get; set; } = default!;
        public SelectList SelectPersonal { get; set; } = default!;

        public List<int> AniosCampana { get; set; } = new();

        [BindProperty]
        public TareaInputModel TareaInput { get; set; } = new();

        [BindProperty(SupportsGet = true)]
        public DateTime? FiltroFechaInicio { get; set; }

        [BindProperty(SupportsGet = true)]
        public DateTime? FiltroFechaFin { get; set; }

        public class TareaInputModel
        {
            public int Id { get; set; }
            public string Tarea { get; set; } = string.Empty;
            public int TipoTareaId { get; set; }
            public string? NuevoTipo { get; set; }
            public string? PersonaSolicitante { get; set; }
            public int PersonaAsignadaId { get; set; }
            public DateTime FechaSolicitud { get; set; } = DateTime.Today;
            public string? Objetivo { get; set; }
            public string? Observaciones { get; set; }
            public string? NuevoComentario { get; set; }
            public string? Estatus { get; set; }
            public DateTime? FechaRealizacion { get; set; }
        }

        public class CampanaResumenDTO
        {
            public int TotalClientes { get; set; }
            public int EncuestasFinalizadas { get; set; }
            public int SeguimientoPendiente { get; set; }
            public int EncuestasEnCurso { get; set; }
            public int Porcentaje { get; set; }
            public int ContactadosHoy { get; set; }
        }

        private JsonResult Error(string mensaje)
        {
            return new JsonResult(new { success = false, message = mensaje });
        }

        private static bool EsResuelta(string estatus)
        {
            return estatus.Equals("Resuelta", StringComparison.OrdinalIgnoreCase);
        }

        public async Task OnGetAsync()
        {
            var queryTareas = _context.TareasProgramadas.AsNoTracking().AsQueryable();

            // con una sola fecha se busca ese dia exacto, con las dos todo el rango
            if (FiltroFechaInicio.HasValue || FiltroFechaFin.HasValue)
            {
                bool porSolicitud = FiltroFechaInicio.HasValue;
                bool porRealizacion = FiltroFechaFin.HasValue;
                var inicio = (FiltroFechaInicio ?? FiltroFechaFin)!.Value.Date;
                var fin = (FiltroFechaFin ?? FiltroFechaInicio)!.Value.Date.AddDays(1).AddTicks(-1);

                queryTareas = queryTareas.Where(t =>
                    (porSolicitud && t.FechaSolicitud >= inicio && t.FechaSolicitud <= fin) ||
                    (porRealizacion && t.FechaRealizacion >= inicio && t.FechaRealizacion <= fin));
            }

            ListaTareas = await queryTareas
                .OrderByDescending(t => t.FechaCreacion)
                .Select(t => new TareaProgramada
                {
                    Id = t.Id,
                    Tarea = t.Tarea,
                    TipoTareaId = t.TipoTareaId,
                    PersonaSolicitante = t.PersonaSolicitante,
                    PersonaAsignadaId = t.PersonaAsignadaId,
                    FechaSolicitud = t.FechaSolicitud,
                    Objetivo = t.Objetivo,
                    Observaciones = t.Observaciones,
                    Estatus = string.IsNullOrWhiteSpace(t.Estatus) ? "Pendiente" : t.Estatus,
                    FechaRealizacion = t.FechaRealizacion,
                    FechaCreacion = t.FechaCreacion,
                    CreadoPorId = t.CreadoPorId,

                    TipoTarea = _context.TiposTareaProgramada
                        .Where(tp => tp.Id == t.TipoTareaId)
                        .Select(tp => new TipoTareaProgramada { Id = tp.Id, Nombre = tp.Nombre })
                        .FirstOrDefault(),

                    PersonaAsignada = _context.Personal
                        .Where(p => p.Id == t.PersonaAsignadaId)
                        .Select(p => new Models.Personal { Id = p.Id, Nombre = p.Nombre })
                        .FirstOrDefault()
                })
                .ToListAsync();

            var tipos = await _context.TiposTareaProgramada.AsNoTracking().OrderBy(t => t.Nombre).ToListAsync();
            SelectTipos = new SelectList(tipos, "Id", "Nombre");

            var personalList = await _context.Personal
                .AsNoTracking()
                .Where(p => p.Activo)
                .OrderBy(p => p.Nombre)
                .Select(p => new { p.Id, p.Nombre })
                .ToListAsync();

            SelectPersonal = new SelectList(personalList, "Nombre", "Nombre");

            // solo el personal de Soporte Tecnico
            var personalSoporte = await _context.Personal
                .AsNoTracking()
                .Where(p => p.Activo && (p.Area == "Soporte Técnico" || p.Area == "Soporte Tecnico"))
                .OrderBy(p => p.Nombre)
                .Select(p => new { p.Id, p.Nombre })
                .ToListAsync();

            SelectUsuarios = new SelectList(personalSoporte, "Id", "Nombre");

            // años con campaña + el actual
            AniosCampana = await _context.CampanaRenovacion
                .Select(c => c.Anio)
                .Distinct()
                .ToListAsync();

            if (!AniosCampana.Contains(DateTime.Now.Year)) AniosCampana.Add(DateTime.Now.Year);
            AniosCampana.Sort();
        }

        public async Task<IActionResult> OnPostGuardarTareaAsync()
        {
            // Id = 0 es nueva, si no es edicion
            var accion = TareaInput.Id == 0 ? Accion.Crear : Accion.Editar;
            if (!await _permisos.PuedeAsync(Modulos.TareasGenerales, accion))
            {
                return PermisosFilter.RespuestaSinPermiso(HttpContext);
            }

            string nombreTipo = (TareaInput.NuevoTipo ?? "").Trim();
            if (TareaInput.TipoTareaId == -1 && nombreTipo == "")
            {
                return Error("Escribe el nombre del nuevo tipo de tarea.");
            }

            try
            {
                // -1 = tipo nuevo escrito a mano, si ya existe con ese nombre se usa el que hay
                if (TareaInput.TipoTareaId == -1)
                {
                    var tipo = await _context.TiposTareaProgramada
                        .FirstOrDefaultAsync(t => t.Nombre.ToLower() == nombreTipo.ToLower());

                    if (tipo == null)
                    {
                        tipo = new TipoTareaProgramada { Nombre = nombreTipo };
                        _context.TiposTareaProgramada.Add(tipo);
                        await _context.SaveChangesAsync();
                    }

                    TareaInput.TipoTareaId = tipo.Id;
                }

                TareaProgramada? tarea;

                if (TareaInput.Id == 0)
                {
                    tarea = new TareaProgramada
                    {
                        Observaciones = "",
                        FechaCreacion = DateTime.Now,
                        CreadoPorId = HttpContext.Session.GetInt32("IdUsuario") ?? 0
                    };
                    _context.TareasProgramadas.Add(tarea);
                }
                else
                {
                    tarea = await _context.TareasProgramadas.FindAsync(TareaInput.Id);
                }

                if (tarea != null)
                {
                    tarea.Tarea = TareaInput.Tarea;
                    tarea.TipoTareaId = TareaInput.TipoTareaId;
                    tarea.PersonaSolicitante = TareaInput.PersonaSolicitante ?? "Sin Especificar";
                    tarea.PersonaAsignadaId = TareaInput.PersonaAsignadaId;
                    tarea.FechaSolicitud = TareaInput.FechaSolicitud.Date;
                    tarea.Objetivo = TareaInput.Objetivo;
                    tarea.Estatus = string.IsNullOrWhiteSpace(TareaInput.Estatus) ? "Pendiente" : TareaInput.Estatus;

                    // la fecha de realizacion solo existe si esta Resuelta
                    tarea.FechaRealizacion = EsResuelta(tarea.Estatus)
                        ? TareaInput.FechaRealizacion ?? tarea.FechaRealizacion ?? DateTime.Today
                        : null;

                    // el comentario nuevo va arriba con la fecha y quien lo agrego
                    if (!string.IsNullOrWhiteSpace(TareaInput.NuevoComentario))
                    {
                        string usuario = HttpContext.Session.GetString("NombreCompleto") ?? "";
                        tarea.Observaciones = Solicitud.AgregarComentario(tarea.Observaciones, usuario, TareaInput.NuevoComentario);
                    }
                }

                await _context.SaveChangesAsync();
                return new JsonResult(new { success = true, message = "Se han actualizado los datos de manera correcta" });
            }
            catch (Exception ex)
            {
                return Error($"Error al guardar: {(ex.InnerException ?? ex).Message}");
            }
        }

        public async Task<IActionResult> OnGetObtenerTareaAsync(int id)
        {
            var tarea = await _context.TareasProgramadas.FindAsync(id);
            if (tarea == null) return NotFound();

            // el nombre sirve si la persona ya no es de Soporte (tareas antiguas)
            string? personaAsignadaNombre = await _context.Personal
                .Where(p => p.Id == tarea.PersonaAsignadaId)
                .Select(p => p.Nombre)
                .FirstOrDefaultAsync();

            return new JsonResult(new
            {
                personaAsignadaNombre,
                id = tarea.Id,
                tarea = tarea.Tarea,
                tipoTareaId = tarea.TipoTareaId,
                personaSolicitante = tarea.PersonaSolicitante,
                personaAsignadaId = tarea.PersonaAsignadaId,
                fechaSolicitud = tarea.FechaSolicitud.ToString("yyyy-MM-dd"),
                fechaRealizacion = tarea.FechaRealizacion?.ToString("yyyy-MM-dd") ?? "",
                objetivo = tarea.Objetivo,
                observaciones = tarea.Observaciones,
                estatus = tarea.Estatus ?? "Pendiente"
            });
        }

        [Permiso(Accion.Editar)]
        public async Task<IActionResult> OnPostCambiarEstatusAsync(int id, string nuevoEstatus)
        {
            try
            {
                var tarea = await _context.TareasProgramadas.FindAsync(id);
                if (tarea == null) return NotFound();

                string estatusAnterior = string.IsNullOrWhiteSpace(tarea.Estatus) ? "Pendiente" : tarea.Estatus;
                tarea.Estatus = nuevoEstatus;

                tarea.FechaRealizacion = EsResuelta(nuevoEstatus) ? DateTime.Today : null;

                await _context.SaveChangesAsync();

                return new JsonResult(new
                {
                    success = true,
                    message = $"Se cambió el estatus de \"{estatusAnterior}\" a \"{nuevoEstatus}\" de manera correcta",
                    estatusAnterior,
                    nuevoEstatus,
                    fechaRealizacion = tarea.FechaRealizacion?.ToString("dd/MM/yyyy") ?? "-",
                    fechaRealizacionIso = tarea.FechaRealizacion?.ToString("yyyy-MM-dd") ?? ""
                });
            }
            catch (Exception ex)
            {
                return Error($"Error al actualizar el estatus: {ex.Message}");
            }
        }

        [Permiso(Accion.Eliminar)]
        public async Task<IActionResult> OnPostEliminarTareaAsync(int id)
        {
            try
            {
                var tarea = await _context.TareasProgramadas.FindAsync(id);
                if (tarea == null) return NotFound();

                // una tarea resuelta solo la puede borrar un Admin
                if (tarea.Estatus == "Resuelta" && !_permisos.EsAdmin)
                {
                    return Error("No tienes permisos para eliminar tareas marcadas como resueltas.");
                }

                _context.TareasProgramadas.Remove(tarea);
                await _context.SaveChangesAsync();

                return new JsonResult(new { success = true, message = "La tarea se ha eliminado de manera correcta." });
            }
            catch (Exception ex)
            {
                return Error($"Error al eliminar: {ex.Message}");
            }
        }

        // el js manda en JSON lo que se ve en la vista previa
        [Permiso(Accion.Exportar)]
        public IActionResult OnPostPdf(string datos)
        {
            var opciones = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var reporte = JsonSerializer.Deserialize<TareasProgramadasPdf.DatosReporte>(datos ?? "{}", opciones)
                          ?? new TareasProgramadasPdf.DatosReporte();

            byte[] pdf = TareasProgramadasPdf.Generar(reporte, DateTime.Now);

            return File(pdf, "application/pdf", $"ReporteTareasProgramadasGenerales_{DateTime.Now:dd-MM-yyyy}.pdf");
        }

        public async Task<IActionResult> OnGetResumenCampanaAsync(int mes, int anio)
        {
            var resumen = new CampanaResumenDTO();

            var campana = await _context.CampanaRenovacion
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Mes == mes && c.Anio == anio);

            if (campana != null)
            {
                var detalles = await _context.CampanaRenovacionDetalle
                    .AsNoTracking()
                    .Where(d => d.CampanaId == campana.Id)
                    .ToListAsync();

                int Contar(string estatus) =>
                    detalles.Count(d => (d.Estatus ?? "").Trim().Equals(estatus, StringComparison.OrdinalIgnoreCase));

                resumen.TotalClientes = detalles.Count;
                resumen.EncuestasFinalizadas = Contar("Cerrado");
                resumen.EncuestasEnCurso = Contar("En curso");
                resumen.SeguimientoPendiente = Contar("Pendiente");

                resumen.Porcentaje = resumen.TotalClientes > 0
                    ? (int)Math.Round((double)resumen.EncuestasFinalizadas / resumen.TotalClientes * 100)
                    : 0;

                string fechaHoy = DateTime.Now.ToString("dd/MM/yyyy");
                resumen.ContactadosHoy = detalles.Count(d => !string.IsNullOrWhiteSpace(d.ComentariosAdicionales) && d.ComentariosAdicionales.Contains(fechaHoy));
            }

            return new JsonResult(resumen);
        }
    }
}
