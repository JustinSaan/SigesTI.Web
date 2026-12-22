using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SigesTI.Web.Data;
using SigesTI.Web.Seguridad;
using SigesTI.Web.Models;

namespace SigesTI.Web.Pages.Solicitudes
{
    [Modulo(Modulos.GenerarSolicitud)]
    public class GenerarModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly NotificacionesService _notificaciones;

        public GenerarModel(ApplicationDbContext context, NotificacionesService notificaciones)
        {
            _context = context;
            _notificaciones = notificaciones;
        }

        [BindProperty]
        public Solicitud NuevaSolicitud { get; set; } = new Solicitud();

        [BindProperty]
        public string AreaAuxiliar { get; set; } = null!;

        [BindProperty]
        public string[] SistemasSeleccionados { get; set; } = Array.Empty<string>();

        [BindProperty]
        public string ImpresoraConfiguradaAux { get; set; } = "No";

        public List<SelectListItem> AreasOptions { get; set; } = new();
        public List<SelectListItem> SoporteOptions { get; set; } = new();
        public List<SelectListItem> AdminOptions { get; set; } = new();

        public List<string> SistemasRequerimientos { get; set; } = new();

        public void OnGet()
        {
            AreasOptions = OpcionesSolicitud.Areas();
            SoporteOptions = OpcionesSolicitud.Soporte(_context);
            AdminOptions = OpcionesSolicitud.Autorizadores(_context);
            SistemasRequerimientos = OpcionesSolicitud.Sistemas(_context);
        }

        // responde JSON para mostrar el resultado con SweetAlert
        [Permiso(Accion.Crear)]
        public IActionResult OnPost()
        {
            // campos auxiliares que no son de la solicitud
            ModelState.Remove("AreaAuxiliar");
            ModelState.Remove("ImpresoraConfiguradaAux");

            if (!ModelState.IsValid)
            {
                return Error("Por favor, rellene todos los campos requeridos.");
            }

            if (string.IsNullOrWhiteSpace(NuevaSolicitud.DescripcionRequisito))
            {
                return Error("Escriba la descripción del requisito.");
            }

            var personal = _context.Personal.FirstOrDefault(p => p.Id == NuevaSolicitud.IdPersonal && !p.Eliminado);
            if (personal == null)
            {
                return Error("Seleccione un solicitante válido.");
            }

            // toda solicitud nueva pasa primero por la autorizacion de la persona elegida
            bool autorizadorValido = _context.Personal.Any(p =>
                p.Nombre == NuevaSolicitud.AutorizaAdmin && p.PuedeAutorizar && p.Activo);

            if (string.IsNullOrWhiteSpace(NuevaSolicitud.AutorizaAdmin) || !autorizadorValido)
            {
                return Error("Selecciona quién autoriza la solicitud.");
            }

            // se resuelve hasta despues de autorizada, en Consultar
            NuevaSolicitud.Estatus = EstatusSolicitud.PorAutorizar;
            NuevaSolicitud.FechaEntrega = null;

            if (NuevaSolicitud.ReqSistemas && SistemasSeleccionados.Length > 0)
            {
                NuevaSolicitud.SistemasDetalle = string.Join(", ", SistemasSeleccionados);
            }

            NuevaSolicitud.TieneImpresoraConfigurada = ImpresoraConfiguradaAux;

            NuevaSolicitud.DescripcionRequisito = NuevaSolicitud.DescripcionRequisito.Trim();
            NuevaSolicitud.DescripcionProblema = null;

            _context.Solicitudes.Add(NuevaSolicitud);
            _context.SaveChanges();

            bool administradorNotificado = _notificaciones.SolicitarAutorizacion(NuevaSolicitud, personal.Nombre);
            _notificaciones.SolicitarFirmaResponsable(NuevaSolicitud, personal);

            _notificaciones.ActualizarPendientesSoporte(NuevaSolicitud.EjecutivoAsignado, avisar: true);
            _context.SaveChanges();

            return new JsonResult(new
            {
                success = true,
                autorizador = NuevaSolicitud.AutorizaAdmin,
                administradorNotificado
            });
        }

        private JsonResult Error(string mensaje)
        {
            return new JsonResult(new { success = false, message = mensaje });
        }

        public JsonResult OnGetFiltrarPersonal(string area)
        {
            var listaPersonal = _context.Personal
                .Where(p => p.Area == area && !p.Eliminado)
                .Select(p => new
                {
                    id = p.Id,
                    nombre = p.Nombre,
                    correo = p.Correo,
                    puesto = p.Puesto,
                    esResponsable = p.EsResponsable
                }).ToList();

            return new JsonResult(listaPersonal);
        }
    }

    // opciones de los combos, las usan Generar y Consultar
    public static class OpcionesSolicitud
    {
        public static List<SelectListItem> Areas()
        {
            string[] areas = { "Ventas", "Administración", "Soporte Técnico", "Consultoría", "Cobranza" };
            return areas.Select(a => new SelectListItem { Value = a, Text = a }).ToList();
        }

        public static List<SelectListItem> Soporte(ApplicationDbContext context)
        {
            return context.Personal
                .Where(p => !p.Eliminado && (p.Area == "Soporte Técnico" || p.Area == "Soporte" || p.Area == "Sistemas"))
                .Select(p => new SelectListItem { Value = p.Nombre, Text = p.Nombre })
                .ToList();
        }

        // solo las personas marcadas como "Puede autorizar" en Personal
        public static List<SelectListItem> Autorizadores(ApplicationDbContext context)
        {
            return context.Personal
                .Where(p => p.PuedeAutorizar && p.Activo)
                .OrderBy(p => p.Nombre)
                .Select(p => new SelectListItem { Value = p.Nombre, Text = p.Nombre })
                .ToList();
        }

        public static List<string> Sistemas(ApplicationDbContext context)
        {
            return context.SistemasTicket
                .Where(s => s.Activo && s.EnRequerimientos)
                .OrderBy(s => s.Orden).ThenBy(s => s.Nombre)
                .Select(s => s.Nombre)
                .ToList();
        }
    }
}
