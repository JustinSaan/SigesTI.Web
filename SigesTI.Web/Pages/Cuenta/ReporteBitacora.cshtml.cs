using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SigesTI.Web.Data;
using SigesTI.Web.Seguridad;
using SigesTI.Web.Models;

namespace SigesTI.Web.Pages.Cuenta
{
    [Modulo(Modulos.Cuenta)]
    public class ReporteBitacoraModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public ReporteBitacoraModel(
            ApplicationDbContext context)
        {
            _context = context;
        }

        public IList<BitacoraUsuario> Registros { get; set; }
            = new List<BitacoraUsuario>();

        [BindProperty(SupportsGet = true)]
        public string? FiltroNombre { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? FiltroCorreo { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? FiltroModulo { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? FiltroAccion { get; set; }

        [BindProperty(SupportsGet = true)]
        public DateTime? FechaInicio { get; set; }

        [BindProperty(SupportsGet = true)]
        public DateTime? FechaFin { get; set; }

        public DateTime FechaGeneracion { get; set; }

        [Permiso(Accion.Exportar)]
        public async Task OnGetAsync()
        {
            FechaGeneracion = DateTime.Now;
            Registros = await CargarRegistrosAsync();
        }

        [Permiso(Accion.Exportar)]
        public async Task<IActionResult> OnGetPdfAsync(bool ver = false)
        {
            var registros = await CargarRegistrosAsync();
            DateTime ahora = DateTime.Now;

            byte[] pdf = ReporteBitacoraPdf.Generar(registros, ahora);

            // ver: se abre en el navegador para imprimirlo desde el celular
            return ver
                ? File(pdf, "application/pdf")
                : File(pdf, "application/pdf", $"BitacoraDeActividades_{ahora:dd-MM-yyyy}.pdf");
        }

        private async Task<List<BitacoraUsuario>> CargarRegistrosAsync()
        {
            var consulta = _context.BitacoraUsuarios
                .AsNoTracking();

            if (!string.IsNullOrWhiteSpace(FiltroNombre))
            {
                consulta = consulta.Where(b => b.NombreCompleto == FiltroNombre);
            }

            if (!string.IsNullOrWhiteSpace(FiltroCorreo))
            {
                consulta = consulta.Where(b => b.Correo == FiltroCorreo);
            }

            if (!string.IsNullOrWhiteSpace(FiltroModulo))
            {
                consulta = consulta.Where(b => b.Modulo == FiltroModulo);
            }

            if (!string.IsNullOrWhiteSpace(FiltroAccion))
            {
                consulta = consulta.Where(b => b.Accion == FiltroAccion);
            }

            if (FechaInicio.HasValue)
            {
                DateTime inicio = FechaInicio.Value.Date;
                consulta = consulta.Where(b => b.FechaHora >= inicio);
            }

            if (FechaFin.HasValue)
            {
                DateTime fin = FechaFin.Value.Date.AddDays(1);
                consulta = consulta.Where(b => b.FechaHora < fin);
            }

            return await consulta
                .OrderByDescending(b => b.FechaHora)
                .ToListAsync();
        }

        public static string ObtenerClaseAccion(string accion)
        {
            string texto = accion.ToLower();

            if (texto.Contains("cre"))
            {
                return "creacion";
            }

            if (texto.Contains("edit") || texto.Contains("edic") || texto.Contains("contraseña"))
            {
                return "edicion";
            }

            if (texto.Contains("elimin") || texto.Contains("depur"))
            {
                return "eliminacion";
            }

            return "acceso";
        }

        // "Lunes, 26 de octubre de 2026"
        public static string TituloDia(DateTime fecha)
        {
            string texto = fecha.ToString("dddd, d 'de' MMMM 'de' yyyy", new System.Globalization.CultureInfo("es-MX"));
            return char.ToUpper(texto[0]) + texto[1..];
        }
    }
}
