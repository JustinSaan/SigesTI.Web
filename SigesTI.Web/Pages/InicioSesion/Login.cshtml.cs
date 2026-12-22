using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SigesTI.Web.Data;
using SigesTI.Web.Models;
using SigesTI.Web.Seguridad;
using System.ComponentModel.DataAnnotations;

namespace SigesTI.Web.Pages.InicioSesion
{
    public class LoginModel : PageModel
    {
        // cuenta con contraseña temporal que esta cambiando su contraseña
        private const string ClaveCambioPassword = "UsuarioCambioPasswordId";

        private readonly ApplicationDbContext _context;
        private readonly SesionesActivas _sesionesActivas;
        private readonly PasswordHasher<UsuarioSistema> _passwordHasher = new();

        public LoginModel(ApplicationDbContext context, SesionesActivas sesionesActivas)
        {
            _context = context;
            _sesionesActivas = sesionesActivas;
        }

        [BindProperty]
        public DatosLogin Login { get; set; } = new();

        public bool MostrarModalCambio { get; set; }

        public string MensajeCambio { get; set; } = string.Empty;

        // login.js muestra la alerta de estos dos
        public bool SesionEnOtroEquipo { get; set; }
        public bool SesionCaducada { get; set; }

        public IActionResult OnGet(bool caducada = false)
        {
            if (HttpContext.Session.GetInt32("IdUsuario") != null)
            {
                return RedirectToPage("/Index");
            }

            SesionCaducada = caducada;
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid) return Page();

            string nombreUsuario = Login.Usuario.Trim();
            var usuario = await _context.UsuariosSistema.FirstOrDefaultAsync(u => u.NombreUsuario == nombreUsuario);

            if (usuario == null) return PaginaConError("El usuario o la contraseña son incorrectos.");
            if (!usuario.Activo) return PaginaConError("Tu cuenta se encuentra inactiva.");

            if (!await VerificarPasswordAsync(usuario, Login.Password))
            {
                return PaginaConError("El usuario o la contraseña son incorrectos.");
            }

            // con contraseña temporal todavia no entra al sistema
            if (usuario.RequiereCambioPassword)
            {
                HttpContext.Session.SetInt32(ClaveCambioPassword, usuario.IdUsuario);
                MostrarModalCambio = true;
                return Page();
            }

            // solo una sesion por usuario: la otra debe cerrarse o expirar primero
            if (_sesionesActivas.TieneOtraSesion(usuario.IdUsuario, HttpContext.Session.Id))
            {
                SesionEnOtroEquipo = true;
                return Page();
            }

            HttpContext.Session.SetInt32("IdUsuario", usuario.IdUsuario);
            HttpContext.Session.SetString("Usuario", usuario.NombreUsuario);
            HttpContext.Session.SetString("NombreCompleto", usuario.NombreCompleto);
            HttpContext.Session.SetString("Rol", usuario.Rol);
            _sesionesActivas.Registrar(usuario.IdUsuario, HttpContext.Session.Id);

            usuario.UltimoAcceso = DateTime.Now;
            await _context.SaveChangesAsync();

            return RedirectToPage("/Index");
        }

        public async Task<IActionResult> OnPostCambiarPasswordAsync(string passwordNueva, string confirmarPassword)
        {
            int? idUsuario = HttpContext.Session.GetInt32(ClaveCambioPassword);
            if (idUsuario == null)
            {
                return PaginaConError("La solicitud para cambiar la contraseña expiró.");
            }

            MostrarModalCambio = true;

            if (string.IsNullOrWhiteSpace(passwordNueva) || string.IsNullOrWhiteSpace(confirmarPassword))
            {
                MensajeCambio = "Debes completar ambos campos.";
                return Page();
            }

            if (passwordNueva.Length < 6)
            {
                MensajeCambio = "La contraseña debe tener al menos 6 caracteres.";
                return Page();
            }

            if (passwordNueva != confirmarPassword)
            {
                MensajeCambio = "Las contraseñas no coinciden.";
                return Page();
            }

            var usuario = await _context.UsuariosSistema.FirstOrDefaultAsync(u => u.IdUsuario == idUsuario.Value);
            if (usuario == null)
            {
                HttpContext.Session.Remove(ClaveCambioPassword);
                MostrarModalCambio = false;
                return PaginaConError("No fue posible encontrar la cuenta.");
            }

            usuario.PasswordHash = _passwordHasher.HashPassword(usuario, passwordNueva);
            usuario.RequiereCambioPassword = false;
            await _context.SaveChangesAsync();
            HttpContext.Session.Remove(ClaveCambioPassword);

            // no se crea la sesion, debe entrar otra vez con la contraseña nueva
            TempData["PasswordCambiada"] = true;
            return RedirectToPage();
        }

        private async Task<bool> VerificarPasswordAsync(UsuarioSistema usuario, string password)
        {
            try
            {
                return _passwordHasher.VerifyHashedPassword(usuario, usuario.PasswordHash, password)
                    != PasswordVerificationResult.Failed;
            }
            catch (FormatException)
            {
                // contraseñas antiguas guardadas sin hash: si coincide se guarda ya con hash
                if (usuario.PasswordHash != password) return false;

                usuario.PasswordHash = _passwordHasher.HashPassword(usuario, password);
                await _context.SaveChangesAsync();
                return true;
            }
        }

        private PageResult PaginaConError(string mensaje)
        {
            ModelState.AddModelError(string.Empty, mensaje);
            return Page();
        }

        public class DatosLogin
        {
            [Required(ErrorMessage = "Ingresa tu usuario.")]
            [Display(Name = "Usuario")]
            public string Usuario { get; set; } = string.Empty;

            [Required(ErrorMessage = "Ingresa tu contraseña.")]
            [DataType(DataType.Password)]
            [Display(Name = "Contraseña")]
            public string Password { get; set; } = string.Empty;
        }
    }
}
