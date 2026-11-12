using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SigesTI.Web.Data;
using SigesTI.Web.Seguridad;
using SigesTI.Web.Models;
using System;
using System.Collections.Generic;
using System.Linq;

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

        // Sistemas del catálogo habilitados para Requerimientos
        public List<string> SistemasRequerimientos { get; set; } = new();

        public void OnGet()
        {
            SistemasRequerimientos = _context.SistemasTicket
                .Where(s => s.Activo && s.EnRequerimientos)
                .OrderBy(s => s.Orden).ThenBy(s => s.Nombre)
                .Select(s => s.Nombre)
                .ToList();

            AreasOptions = new List<SelectListItem>
            {
                new SelectListItem { Value = "Ventas", Text = "Ventas" },
                new SelectListItem { Value = "Administración", Text = "Administración" },
                new SelectListItem { Value = "Soporte Técnico", Text = "Soporte Técnico" },
                new SelectListItem { Value = "Consultoría", Text = "Consultoría" },
                new SelectListItem { Value = "Cobranza", Text = "Cobranza" }
            };

            SoporteOptions = _context.Personal
                .Where(p => p.Area == "Soporte Técnico" || p.Area == "Soporte" || p.Area == "Sistemas")
                .Select(p => new SelectListItem
                {
                    Value = p.Nombre,
                    Text = p.Nombre
                }).ToList();

            // Solo las personas marcadas como "Puede autorizar" en Administración de Personal
            AdminOptions = _context.Personal
                .Where(p => p.PuedeAutorizar && p.Activo)
                .OrderBy(p => p.Nombre)
                .Select(p => new SelectListItem
                {
                    Value = p.Nombre,
                    Text = p.Nombre
                }).ToList();
        }

        // Responde JSON para que el frontend muestre el resultado con SweetAlert2
        [Permiso(Accion.Crear)]
        public IActionResult OnPost()
        {
            // Campos auxiliares que no forman parte de la solicitud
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

            var personal = _context.Personal.FirstOrDefault(p => p.Id == NuevaSolicitud.IdPersonal);
            if (personal == null)
            {
                return Error("Seleccione un solicitante válido.");
            }

            // Toda solicitud nueva pasa primero por la autorización de la persona elegida
            bool autorizadorValido = _context.Personal.Any(p =>
                p.Nombre == NuevaSolicitud.AutorizaAdmin && p.PuedeAutorizar && p.Activo);

            if (string.IsNullOrWhiteSpace(NuevaSolicitud.AutorizaAdmin) || !autorizadorValido)
            {
                return Error("Selecciona quién autoriza la solicitud.");
            }

            // Se resuelve hasta después de autorizada, en Consultar solicitudes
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

            _notificaciones.ActualizarPendientesSoporte(NuevaSolicitud.EjecutivoAsignado, avisar: true);
            _context.SaveChanges();

            return new JsonResult(new
            {
                success = true,
                autorizador = NuevaSolicitud.AutorizaAdmin,
                administradorNotificado
            });
        }

        private string NombreUsuarioSesion()
        {
            return HttpContext.Session.GetString("NombreCompleto")
                ?? HttpContext.Session.GetString("NombreUsuario")
                ?? "Sistema";
        }

        private JsonResult Error(string mensaje)
        {
            return new JsonResult(new { success = false, message = mensaje });
        }

        public JsonResult OnGetFiltrarPersonal(string area)
        {
            var listaPersonal = _context.Personal
                .Where(p => p.Area == area)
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
}