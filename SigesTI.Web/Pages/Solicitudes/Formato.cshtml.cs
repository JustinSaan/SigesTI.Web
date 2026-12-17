using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SigesTI.Web.Data;
using SigesTI.Web.Models;
using SigesTI.Web.Seguridad;

namespace SigesTI.Web.Pages.Solicitudes
{
    // no lleva [Modulo] porque tambien lo abre quien autoriza aunque no tenga acceso al modulo
    public class FormatoModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly PermisosService _permisos;
        private readonly IWebHostEnvironment _entorno;

        public FormatoModel(ApplicationDbContext context, PermisosService permisos, IWebHostEnvironment entorno)
        {
            _context = context;
            _permisos = permisos;
            _entorno = entorno;
        }

        public Solicitud Solicitud { get; set; } = null!;

        public string Folio => Solicitud.IdSolicitud.ToString("D4");

        public string ResponsableArea { get; set; } = "Sin jefe asignado";

        public bool TieneResponsable => ResponsableArea != "Sin jefe asignado";

        // debajo de la firma de quien entrega: "Sistemas" si es de esa area, si no "Sistemas (Soporte Técnico)"
        public string AreaEntrega { get; set; } = "Sistemas (Soporte Técnico)";

        public string Descripcion { get; set; } = "";

        public List<ComentarioHistorial> Seguimiento { get; set; } = new();

        public List<string> Sistemas { get; set; } = new();

        public DateTime FechaGeneracion { get; set; }

        public bool TieneEntrega => Solicitud.Estatus == EstatusSolicitud.Resuelto
                                    && Solicitud.FechaEntrega.HasValue
                                    && Solicitud.FechaEntrega.Value.Year > 1901;

        public bool HayConfiguraciones => Sistemas.Any()
                                          || !string.IsNullOrWhiteSpace(Solicitud.NuevaUnidadRed)
                                          || !string.IsNullOrWhiteSpace(Solicitud.DetalleImpresora);

        public async Task<IActionResult> OnGetAsync(int id)
        {
            var resultado = await CargarAsync(id);
            return resultado ?? Page();
        }

        // el mismo formato en pdf; con "ver" se abre en el navegador en lugar de descargarse
        public async Task<IActionResult> OnGetPdfAsync(int id, bool ver = false)
        {
            var resultado = await CargarAsync(id);
            if (resultado != null) return resultado;

            byte[] pdf = SolicitudPdf.Generar(this);

            return ver
                ? File(pdf, "application/pdf")
                : File(pdf, "application/pdf", $"Requerimiento{Folio}_{FechaGeneracion:dd-MM-yyyy}.pdf");
        }

        /*
         * Registro de prueba para revisar las firmas (Solicitudes/PruebaFirmas).
         * No se lee ni se guarda nada en la base de datos: las firmas vienen de la sesión.
         * Solo existe en Development.
         */
        public IActionResult OnGetPrueba()
        {
            if (!_entorno.IsDevelopment()) return NotFound();

            CargarPrueba();
            return Page();
        }

        public IActionResult OnGetPdfPrueba()
        {
            if (!_entorno.IsDevelopment()) return NotFound();

            CargarPrueba();
            return File(SolicitudPdf.Generar(this), "application/pdf");
        }

        public const string SesionFirmaPrueba = "FirmaPrueba_";

        private void CargarPrueba()
        {
            var sesion = HttpContext.Session;

            Solicitud = new Solicitud
            {
                Personal = new Models.Personal { Nombre = "Solicitante de prueba", Area = "Área de prueba" },
                PuestoSolicitante = "Puesto de prueba",
                Estatus = EstatusSolicitud.Pendiente,
                AutorizaAdmin = "Autoriza de prueba",
                EjecutivoAsignado = "Soporte de prueba",
                FirmaAutoriza = sesion.GetString(SesionFirmaPrueba + "Autoriza"),
                FirmaResponsable = sesion.GetString(SesionFirmaPrueba + "Responsable"),
                FirmaSoporte = sesion.GetString(SesionFirmaPrueba + "Soporte")
            };

            ResponsableArea = "Responsable de prueba";
            Descripcion = "Registro de prueba para revisar las firmas. No está guardado en la base de datos.";
            FechaGeneracion = DateTime.Now;
        }

        // regresa null si todo bien, si no la respuesta de error
        private async Task<IActionResult?> CargarAsync(int id)
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (!await NotificacionesModel.PuedeVerSolicitudAsync(_context, _permisos, id, idUsuario))
            {
                return RedirectToPage("/AccesoDenegado");
            }

            var sol = await _context.Solicitudes
                .AsNoTracking()
                .Include(s => s.Personal)
                .FirstOrDefaultAsync(s => s.IdSolicitud == id);

            if (sol == null) return NotFound();

            Solicitud = sol;
            FechaGeneracion = DateTime.Now;
            (Descripcion, Seguimiento) = Solicitud.LeerDescripcionYSeguimiento(sol.DescripcionRequisito, sol.DescripcionProblema);

            if (sol.ReqSistemas)
            {
                Sistemas = (sol.SistemasDetalle ?? "")
                    .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                    .Where(s => s != "Otros")
                    .ToList();

                if (!string.IsNullOrWhiteSpace(sol.OtrosSistemas))
                {
                    Sistemas.Add(sol.OtrosSistemas);
                }
            }

            string? area = sol.Personal?.Area;
            ResponsableArea = await _context.Personal
                .Where(p => p.Area == area && p.EsResponsable)
                .Select(p => p.Nombre)
                .FirstOrDefaultAsync() ?? "Sin jefe asignado";

            string? areaEjecutivo = await _context.Personal
                .Where(p => p.Nombre == sol.EjecutivoAsignado)
                .Select(p => p.Area)
                .FirstOrDefaultAsync();

            if (areaEjecutivo == "Sistemas")
            {
                AreaEntrega = "Sistemas";
            }

            return null;
        }
    }
}
