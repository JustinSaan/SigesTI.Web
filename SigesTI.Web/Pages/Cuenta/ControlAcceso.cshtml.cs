using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SigesTI.Web.Data;
using SigesTI.Web.Models;
using SigesTI.Web.Seguridad;

namespace SigesTI.Web.Pages.Cuenta
{
    [Modulo(Modulos.Cuenta)]
    public class ControlAccesoModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly PermisosService _permisos;
        private readonly SesionService _sesion;
        private readonly ILogger<ControlAccesoModel> _logger;
        private readonly PasswordHasher<UsuarioSistema> _passwordHasher = new();

        public ControlAccesoModel(
            ApplicationDbContext context,
            PermisosService permisos,
            SesionService sesion,
            ILogger<ControlAccesoModel> logger)
        {
            _context = context;
            _permisos = permisos;
            _sesion = sesion;
            _logger = logger;
        }

        public IList<UsuarioSistema> ListaUsuarios { get; set; } = new List<UsuarioSistema>();
        public IList<BitacoraUsuario> ListaBitacora { get; set; } = new List<BitacoraUsuario>();
        public IList<string> ListaNombresBitacora { get; set; } = new List<string>();
        public IList<string> ListaCorreosBitacora { get; set; } = new List<string>();
        public IList<string> ListaModulosBitacora { get; set; } = new List<string>();
        public IList<string> ListaAccionesBitacora { get; set; } = new List<string>();
        public IList<PermisoRol> ListaPermisos { get; set; } = new List<PermisoRol>();
        public IList<SistemaTicket> ListaSistemas { get; set; } = new List<SistemaTicket>();
        public IList<CategoriaTicket> ListaCategorias { get; set; } = new List<CategoriaTicket>();

        // nombre del sistema en mayusculas -> tickets en curso
        public Dictionary<string, int> TicketsEnCursoPorSistema { get; set; } = new();

        public bool EsAdmin => _permisos.EsAdmin;

        public int IdUsuarioActual => HttpContext.Session.GetInt32("IdUsuario") ?? 0;

        [BindProperty]
        public UsuarioInput UsuarioForm { get; set; } = new();

        public const int MesesMinimosBitacora = 3;

        public DateTime FechaLimiteDepuracion => DateTime.Today.AddMonths(-MesesMinimosBitacora);

        public DateTime UltimoDiaDepurable => FechaLimiteDepuracion.AddDays(-1);

        public async Task OnGetAsync()
        {
            ListaUsuarios = await _context.UsuariosSistema
                .AsNoTracking()
                .OrderBy(u => u.NombreCompleto)
                .ToListAsync();

            ListaBitacora = await _context.BitacoraUsuarios
                .AsNoTracking()
                .OrderByDescending(b => b.FechaHora)
                .ToListAsync();

            ListaNombresBitacora = await _context.BitacoraUsuarios
                .Where(b => b.NombreCompleto != null && b.NombreCompleto != "")
                .Select(b => b.NombreCompleto!)
                .Distinct()
                .OrderBy(nombre => nombre)
                .ToListAsync();

            ListaCorreosBitacora = await _context.BitacoraUsuarios
                .Where(b => b.Correo != null && b.Correo != "")
                .Select(b => b.Correo!)
                .Distinct()
                .OrderBy(correo => correo)
                .ToListAsync();

            ListaModulosBitacora = await _context.BitacoraUsuarios
                .Select(b => b.Modulo)
                .Distinct()
                .OrderBy(modulo => modulo)
                .ToListAsync();

            ListaAccionesBitacora = await _context.BitacoraUsuarios
                .Select(b => b.Accion)
                .Distinct()
                .OrderBy(accion => accion)
                .ToListAsync();

            if (EsAdmin)
            {
                ListaPermisos = await _permisos.ObtenerPermisosAsync();

                ListaSistemas = await _context.SistemasTicket
                    .AsNoTracking()
                    .OrderBy(s => s.Orden).ThenBy(s => s.Nombre)
                    .ToListAsync();

                TicketsEnCursoPorSistema = await _context.Tickets
                    .Where(t => t.Activo && t.Estatus == "En curso")
                    .GroupBy(t => t.Sistema.Trim().ToUpper())
                    .Select(g => new { Sistema = g.Key, Total = g.Count() })
                    .ToDictionaryAsync(e => e.Sistema, e => e.Total);

                ListaCategorias = await _context.CategoriasTicket
                    .AsNoTracking()
                    .Include(c => c.Subcategorias)
                    .OrderBy(c => c.IdSistema).ThenBy(c => c.Nombre)
                    .ToListAsync();
            }
        }

        [Permiso(Accion.Crear)]
        public async Task<IActionResult> OnPostRegistrarUsuarioAsync()
        {
            LimpiarDatosUsuario();

            if (UsuarioForm.NombreCompleto == "" ||
                UsuarioForm.NombreUsuario == "" ||
                UsuarioForm.Correo == "" ||
                UsuarioForm.Rol == "" ||
                UsuarioForm.PasswordTemporal == "")
            {
                return ErrorNuevoUsuario("Todos los campos son obligatorios.");
            }

            if (!Roles.EsValido(UsuarioForm.Rol))
            {
                return ErrorNuevoUsuario("El rol seleccionado no es válido.");
            }

            if (UsuarioForm.Rol == Roles.Admin && !EsAdmin)
            {
                return ErrorNuevoUsuario("Solo un Admin puede crear usuarios con rol Admin.");
            }

            if (UsuarioForm.PasswordTemporal.Length < 8)
            {
                return ErrorNuevoUsuario("La contraseña temporal debe tener al menos 8 caracteres.");
            }

            if (!new EmailAddressAttribute().IsValid(UsuarioForm.Correo))
            {
                return ErrorNuevoUsuario("El correo electrónico no es válido.");
            }

            string usuarioNormalizado = UsuarioForm.NombreUsuario.ToLower();
            string correoNormalizado = UsuarioForm.Correo.ToLower();

            if (await _context.UsuariosSistema.AnyAsync(u => u.NombreUsuario.ToLower() == usuarioNormalizado))
            {
                return ErrorNuevoUsuario("El nombre de usuario ya existe.");
            }

            if (await _context.UsuariosSistema.AnyAsync(u => u.Correo.ToLower() == correoNormalizado))
            {
                return ErrorNuevoUsuario("Ya existe un usuario con ese correo.");
            }

            try
            {
                var usuario = new UsuarioSistema
                {
                    NombreCompleto = UsuarioForm.NombreCompleto,
                    NombreUsuario = UsuarioForm.NombreUsuario,
                    Correo = UsuarioForm.Correo,
                    Rol = UsuarioForm.Rol,
                    Activo = UsuarioForm.Activo,
                    RequiereCambioPassword = true,
                    FechaCreacion = DateTime.Now,
                    PasswordHash = string.Empty,
                    Bitacoras = new List<BitacoraUsuario>()
                };

                usuario.PasswordHash = _passwordHasher.HashPassword(usuario, UsuarioForm.PasswordTemporal);

                _context.UsuariosSistema.Add(usuario);
                await RegistrarBitacora("Creación", $"Creó el usuario {usuario.NombreUsuario}");
                await _context.SaveChangesAsync();

                TempData["Exito"] = "Usuario registrado correctamente.";
                return RedirectToPage();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al registrar el usuario {NombreUsuario}", UsuarioForm.NombreUsuario);
                return ErrorNuevoUsuario("No fue posible guardar el usuario.");
            }
        }

        [Permiso(Accion.Editar)]
        public async Task<IActionResult> OnPostEditarUsuarioAsync()
        {
            LimpiarDatosUsuario();

            if (UsuarioForm.IdUsuario <= 0)
            {
                TempData["Error"] = "El identificador del usuario no es válido.";
                return RedirectToPage();
            }

            if (UsuarioForm.NombreCompleto == "" ||
                UsuarioForm.NombreUsuario == "" ||
                UsuarioForm.Correo == "" ||
                UsuarioForm.Rol == "")
            {
                return ErrorEditar("Todos los campos de edición son obligatorios.");
            }

            if (!Roles.EsValido(UsuarioForm.Rol))
            {
                return ErrorEditar("El rol seleccionado no es válido.");
            }

            if (!new EmailAddressAttribute().IsValid(UsuarioForm.Correo))
            {
                return ErrorEditar("El correo electrónico no es válido.");
            }

            var usuario = await _context.UsuariosSistema.FindAsync(UsuarioForm.IdUsuario);

            if (usuario == null)
            {
                TempData["Error"] = "No se encontró el usuario seleccionado.";
                return RedirectToPage();
            }

            if (!EsAdmin && (usuario.Rol == Roles.Admin || UsuarioForm.Rol == Roles.Admin))
            {
                TempData["Error"] = "Solo un Admin puede modificar cuentas con rol Admin.";
                return RedirectToPage();
            }

            // para que nadie se quede sin acceso
            if (usuario.IdUsuario == IdUsuarioActual && (UsuarioForm.Rol != usuario.Rol || !UsuarioForm.Activo))
            {
                return ErrorEditar("No puedes cambiar tu propio rol ni desactivar tu propia cuenta.");
            }

            string usuarioNormalizado = UsuarioForm.NombreUsuario.ToLower();
            string correoNormalizado = UsuarioForm.Correo.ToLower();

            if (await _context.UsuariosSistema.AnyAsync(u =>
                    u.IdUsuario != UsuarioForm.IdUsuario && u.NombreUsuario.ToLower() == usuarioNormalizado))
            {
                return ErrorEditar("Ya existe ese nombre de usuario. Intenta con otro.");
            }

            if (await _context.UsuariosSistema.AnyAsync(u =>
                    u.IdUsuario != UsuarioForm.IdUsuario && u.Correo.ToLower() == correoNormalizado))
            {
                return ErrorEditar("Ya existe otro usuario con ese correo.");
            }

            try
            {
                usuario.NombreCompleto = UsuarioForm.NombreCompleto;
                usuario.NombreUsuario = UsuarioForm.NombreUsuario;
                usuario.Correo = UsuarioForm.Correo;
                usuario.Rol = UsuarioForm.Rol;
                usuario.Activo = UsuarioForm.Activo;

                await RegistrarBitacora("Edición", $"Editó el usuario {usuario.NombreUsuario}");
                await _context.SaveChangesAsync();
                _sesion.OlvidarUsuario(usuario.IdUsuario);

                TempData["Exito"] = "Usuario actualizado correctamente.";
                return RedirectToPage();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar el usuario {IdUsuario}", UsuarioForm.IdUsuario);
                return ErrorEditar("No fue posible actualizar el usuario.");
            }
        }

        [Permiso(Accion.Eliminar)]
        public async Task<IActionResult> OnPostEliminarUsuarioAsync(int idUsuario)
        {
            var usuario = await _context.UsuariosSistema.FindAsync(idUsuario);

            if (usuario == null)
            {
                TempData["Error"] = "No se encontró el usuario seleccionado.";
                return RedirectToPage();
            }

            if (usuario.IdUsuario == IdUsuarioActual)
            {
                TempData["Error"] = "No puedes eliminar tu propia cuenta.";
                return RedirectToPage();
            }

            if (usuario.Rol == Roles.Admin && !EsAdmin)
            {
                TempData["Error"] = "Solo un Admin puede eliminar cuentas con rol Admin.";
                return RedirectToPage();
            }

            try
            {
                // la bitacora no se pierde, la relacion es SET NULL
                await RegistrarBitacora("Eliminación", $"Eliminó el usuario {usuario.NombreUsuario}");
                _context.UsuariosSistema.Remove(usuario);
                await _context.SaveChangesAsync();
                _sesion.OlvidarUsuario(usuario.IdUsuario);

                TempData["Exito"] = $"Usuario {usuario.NombreUsuario} eliminado correctamente.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al eliminar el usuario {IdUsuario}", idUsuario);
                TempData["Error"] = "No fue posible eliminar el usuario. Revisa si tiene información relacionada.";
            }

            return RedirectToPage();
        }

        [Permiso(Accion.Editar)]
        public async Task<IActionResult> OnPostRestablecerPasswordAsync(int idUsuario)
        {
            var usuario = await _context.UsuariosSistema.FindAsync(idUsuario);

            if (usuario == null)
            {
                TempData["Error"] = "No se encontró el usuario seleccionado.";
                return RedirectToPage();
            }

            if (usuario.Rol == Roles.Admin && !EsAdmin)
            {
                TempData["Error"] = "Solo un Admin puede restablecer la contraseña de un Admin.";
                return RedirectToPage();
            }

            try
            {
                // sin O/0 ni l/1 para que no se confundan
                string passwordTemporal = RandomNumberGenerator.GetString(
                    "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789!@#$%*", 8);

                usuario.PasswordHash = _passwordHasher.HashPassword(usuario, passwordTemporal);
                usuario.RequiereCambioPassword = true;

                await RegistrarBitacora("Restablecer contraseña", $"Restableció la contraseña temporal del usuario {usuario.NombreUsuario}");
                await _context.SaveChangesAsync();
                _sesion.OlvidarUsuario(usuario.IdUsuario);

                TempData["PasswordTemporal"] = passwordTemporal;
                TempData["Exito"] = $"Contraseña temporal generada para {usuario.NombreUsuario}.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al restablecer la contraseña del usuario {IdUsuario}", idUsuario);
                TempData["Error"] = "No fue posible restablecer la contraseña.";
            }

            return RedirectToPage();
        }

        // cada casilla llega como "Rol|Modulo|Accion"
        public async Task<IActionResult> OnPostGuardarPermisosAsync(List<string> permisosMarcados)
        {
            if (!EsAdmin)
            {
                TempData["Error"] = "Solo el rol Admin puede modificar los permisos.";
                return RedirectToPage();
            }

            var marcados = new HashSet<string>(permisosMarcados);
            var nuevosPermisos = new List<PermisoRol>();

            foreach (string rol in Roles.Configurables)
            {
                foreach (var modulo in Modulos.Todos)
                {
                    bool Marcado(Accion accion) =>
                        modulo.Acciones.Contains(accion) &&
                        marcados.Contains($"{rol}|{modulo.Clave}|{accion}");

                    bool puedeVer = Marcado(Accion.Ver);

                    nuevosPermisos.Add(new PermisoRol
                    {
                        Rol = rol,
                        Modulo = modulo.Clave,
                        PuedeVer = puedeVer,
                        PuedeCrear = puedeVer && Marcado(Accion.Crear),
                        PuedeEditar = puedeVer && Marcado(Accion.Editar),
                        PuedeEliminar = puedeVer && Marcado(Accion.Eliminar),
                        PuedeExportar = puedeVer && Marcado(Accion.Exportar)
                    });
                }
            }

            try
            {
                await _permisos.GuardarPermisosAsync(nuevosPermisos);
                await RegistrarBitacora("Edición", "Actualizó los permisos de los roles");
                await _context.SaveChangesAsync();

                TempData["Exito"] = "Permisos actualizados correctamente.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al guardar los permisos de los roles");
                TempData["Error"] = "No fue posible guardar los permisos.";
            }

            return RedirectToPage();
        }

        public async Task<IActionResult> OnGetContarDepuracionAsync(DateTime? desde, DateTime? hasta)
        {
            if (!EsAdmin || !hasta.HasValue)
            {
                return new JsonResult(new { total = 0 });
            }

            int total = await ConsultaDepuracion(desde, hasta.Value).CountAsync();
            return new JsonResult(new { total });
        }

        public async Task<IActionResult> OnPostDepurarBitacoraAsync(DateTime? desde, DateTime? hasta)
        {
            if (!EsAdmin)
            {
                TempData["Error"] = "Solo el rol Admin puede depurar la bitácora.";
                return RedirectToPage();
            }

            if (!hasta.HasValue)
            {
                TempData["Error"] = "Indica hasta qué fecha quieres eliminar registros.";
                return RedirectToPage();
            }

            if (desde.HasValue && desde.Value.Date > hasta.Value.Date)
            {
                TempData["Error"] = "La fecha inicial no puede ser mayor que la fecha final.";
                return RedirectToPage();
            }

            try
            {
                int eliminados = await ConsultaDepuracion(desde, hasta.Value).ExecuteDeleteAsync();

                if (eliminados == 0)
                {
                    TempData["Error"] = "No hay registros que eliminar en ese rango.";
                    return RedirectToPage();
                }

                DateTime hastaReal = hasta.Value.Date < UltimoDiaDepurable ? hasta.Value.Date : UltimoDiaDepurable;

                string rango = desde.HasValue
                    ? $"del {desde.Value:dd/MM/yyyy} al {hastaReal:dd/MM/yyyy}"
                    : $"hasta el {hastaReal:dd/MM/yyyy}";

                await RegistrarBitacora("Depuración", $"Depuró {eliminados} registros de la bitácora {rango}");
                await _context.SaveChangesAsync();

                TempData["Exito"] = $"Se eliminaron {eliminados} registros de la bitácora.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al depurar la bitácora");
                TempData["Error"] = "No fue posible depurar la bitácora.";
            }

            return RedirectToPage();
        }

        // lo de los ultimos 3 meses nunca se borra
        private IQueryable<BitacoraUsuario> ConsultaDepuracion(DateTime? desde, DateTime hasta)
        {
            DateTime fin = hasta.Date.AddDays(1);

            if (fin > FechaLimiteDepuracion)
            {
                fin = FechaLimiteDepuracion;
            }

            var consulta = _context.BitacoraUsuarios.Where(b => b.FechaHora < fin);

            if (desde.HasValue)
            {
                DateTime inicio = desde.Value.Date;
                consulta = consulta.Where(b => b.FechaHora >= inicio);
            }

            return consulta;
        }

        // si el nombre cambia, los tickets se actualizan con el nombre nuevo
        public async Task<IActionResult> OnPostGuardarSistemasAsync([FromBody] List<SistemaTicket> lista)
        {
            if (!EsAdmin)
                return new JsonResult(new { exito = false, mensaje = "Solo el rol Admin puede modificar los sistemas." });

            lista ??= new List<SistemaTicket>();
            foreach (var s in lista)
            {
                s.Nombre = (s.Nombre ?? "").Trim().ToUpper();
                s.ColorFondo = (s.ColorFondo ?? "").Trim().ToUpper();
                s.ColorTexto = (s.ColorTexto ?? "").Trim().ToUpper();
            }

            if (lista.Any(s => s.Nombre == ""))
                return new JsonResult(new { exito = false, mensaje = "Todos los sistemas deben tener nombre." });

            if (lista.Any(s => s.Nombre.Length > 50))
                return new JsonResult(new { exito = false, mensaje = "El nombre de un sistema no puede pasar de 50 caracteres." });

            var repetido = lista.GroupBy(s => s.Nombre).FirstOrDefault(g => g.Count() > 1);
            if (repetido != null)
                return new JsonResult(new { exito = false, mensaje = $"El sistema {repetido.Key} está repetido." });

            var sinUso = lista.FirstOrDefault(s => !s.EnTickets && !s.EnRequerimientos);
            if (sinUso != null)
                return new JsonResult(new { exito = false, mensaje = $"Indica si {sinUso.Nombre} se usa en Tickets, en Requerimientos o en ambos." });

            var colorValido = new Regex("^#[0-9A-F]{6}$");
            if (lista.Any(s => !colorValido.IsMatch(s.ColorFondo) || !colorValido.IsMatch(s.ColorTexto)))
                return new JsonResult(new { exito = false, mensaje = "Hay un color que no es válido." });

            var actuales = await _context.SistemasTicket.ToListAsync();

            foreach (var s in lista.Where(s => !s.Activo))
            {
                var existente = actuales.FirstOrDefault(a => a.IdSistema == s.IdSistema);
                if (existente == null || !existente.Activo) continue;

                int enCurso = await ContarTicketsEnCursoAsync(existente.Nombre);
                if (enCurso > 0)
                    return new JsonResult(new { exito = false, mensaje = MensajeTicketsEnCurso("deshabilitar", existente.Nombre, enCurso) });
            }

            for (int i = 0; i < lista.Count; i++)
            {
                var s = lista[i];
                var existente = actuales.FirstOrDefault(a => a.IdSistema == s.IdSistema);

                if (existente == null)
                {
                    existente = new SistemaTicket();
                    _context.SistemasTicket.Add(existente);
                }
                else if (existente.Nombre != s.Nombre)
                {
                    await _context.Tickets
                        .Where(t => t.Sistema == existente.Nombre)
                        .ExecuteUpdateAsync(u => u.SetProperty(t => t.Sistema, s.Nombre));
                }

                existente.Nombre = s.Nombre;
                existente.ColorFondo = s.ColorFondo;
                existente.ColorTexto = s.ColorTexto;
                existente.Interno = s.Interno;
                existente.Activo = s.Activo;
                existente.EnTickets = s.EnTickets;
                existente.EnRequerimientos = s.EnRequerimientos;
                existente.Orden = i + 1;
            }

            await RegistrarBitacora("Edición", "Actualizó los sistemas de los tickets");
            await _context.SaveChangesAsync();
            return new JsonResult(new { exito = true });
        }

        public async Task<IActionResult> OnPostEliminarSistemaAsync(int idSistema)
        {
            if (!EsAdmin)
                return new JsonResult(new { exito = false, mensaje = "Solo el rol Admin puede eliminar sistemas." });

            var sistema = await _context.SistemasTicket.FindAsync(idSistema);
            if (sistema == null)
                return new JsonResult(new { exito = false, mensaje = "El sistema ya no existe." });

            int enCurso = await ContarTicketsEnCursoAsync(sistema.Nombre);
            if (enCurso > 0)
                return new JsonResult(new { exito = false, mensaje = MensajeTicketsEnCurso("eliminar", sistema.Nombre, enCurso) });

            _context.SistemasTicket.Remove(sistema);
            await RegistrarBitacora("Eliminación", $"Eliminó el sistema {sistema.Nombre}");
            await _context.SaveChangesAsync();
            return new JsonResult(new { exito = true });
        }

        // si el nombre cambia, los tickets se actualizan con el nombre nuevo.
        // no se borran: una deshabilitada ya no se elige pero queda en sus tickets
        public async Task<IActionResult> OnPostGuardarCategoriasAsync([FromBody] List<CategoriaTicket> lista)
        {
            if (!EsAdmin)
                return new JsonResult(new { exito = false, mensaje = "Solo el rol Admin puede modificar las categorías." });

            lista ??= new List<CategoriaTicket>();
            foreach (var c in lista)
            {
                c.Nombre = CategoriaTicket.Normalizar(c.Nombre);
                c.Subcategorias ??= new();
                foreach (var s in c.Subcategorias) s.Nombre = CategoriaTicket.Normalizar(s.Nombre);
            }

            var nombres = lista.Select(c => c.Nombre).Concat(lista.SelectMany(c => c.Subcategorias).Select(s => s.Nombre)).ToList();
            if (nombres.Any(n => n == ""))
                return new JsonResult(new { exito = false, mensaje = "Todas las categorías y subcategorías deben tener nombre." });

            if (nombres.Any(n => n.Length > 100))
                return new JsonResult(new { exito = false, mensaje = "El nombre de una categoría o subcategoría no puede pasar de 100 caracteres." });

            var sistemas = await _context.SistemasTicket.ToDictionaryAsync(s => s.IdSistema, s => s.Nombre);
            var sinSistema = lista.FirstOrDefault(c => !sistemas.ContainsKey(c.IdSistema ?? 0));
            if (sinSistema != null)
                return new JsonResult(new { exito = false, mensaje = $"Elige el sistema de la categoría {sinSistema.Nombre}." });

            // "Error" y "error" cuentan como la misma, pero puede estar en varios sistemas
            var repetida = lista.GroupBy(c => new { c.IdSistema, Nombre = c.Nombre.ToLower() }).FirstOrDefault(g => g.Count() > 1);
            if (repetida != null)
                return new JsonResult(new { exito = false, mensaje = $"La categoría {repetida.First().Nombre} ya existe en ese sistema." });

            var conSubRepetida = lista.FirstOrDefault(c => c.Subcategorias.GroupBy(s => s.Nombre.ToLower()).Any(g => g.Count() > 1));
            if (conSubRepetida != null)
                return new JsonResult(new { exito = false, mensaje = $"La categoría {conSubRepetida.Nombre} tiene subcategorías repetidas." });

            var actuales = await _context.CategoriasTicket.Include(c => c.Subcategorias).ToListAsync();

            foreach (var c in lista)
            {
                var existente = actuales.FirstOrDefault(a => a.IdCategoria == c.IdCategoria);

                if (existente == null)
                {
                    existente = new CategoriaTicket();
                    _context.CategoriasTicket.Add(existente);
                }

                // solo los tickets de su sistema, otro puede tener una con el mismo nombre
                var nombreSistema = sistemas.GetValueOrDefault(existente.IdSistema ?? 0);
                var ticketsCategoria = _context.Tickets
                    .Where(t => t.Categoria == existente.Nombre && t.Sistema == nombreSistema);

                // primero las subcategorias, que se buscan con el nombre anterior de la categoria
                foreach (var s in c.Subcategorias)
                {
                    var sub = existente.Subcategorias.FirstOrDefault(a => a.IdSubcategoria == s.IdSubcategoria && a.IdSubcategoria != 0);

                    if (sub == null)
                    {
                        sub = new SubcategoriaTicket();
                        existente.Subcategorias.Add(sub);
                    }
                    else if (sub.Nombre != s.Nombre)
                    {
                        await ticketsCategoria
                            .Where(t => t.Subcategoria == sub.Nombre)
                            .ExecuteUpdateAsync(u => u.SetProperty(t => t.Subcategoria, s.Nombre));
                    }

                    sub.Nombre = s.Nombre;
                    sub.Activo = s.Activo;
                }

                if (existente.IdCategoria != 0 && existente.Nombre != c.Nombre)
                    await ticketsCategoria.ExecuteUpdateAsync(u => u.SetProperty(t => t.Categoria, c.Nombre));

                existente.Nombre = c.Nombre;
                existente.IdSistema = c.IdSistema;
                existente.Activo = c.Activo;
            }

            await RegistrarBitacora("Edición", "Actualizó las categorías de los tickets");
            await _context.SaveChangesAsync();
            return new JsonResult(new { exito = true });
        }

        public bool PuedeGestionar(UsuarioSistema usuario)
        {
            return EsAdmin || usuario.Rol != Roles.Admin;
        }

        public bool TienePermiso(string rol, string modulo, Accion accion)
        {
            var permiso = ListaPermisos.FirstOrDefault(p => p.Rol == rol && p.Modulo == modulo);

            if (permiso == null)
            {
                return false;
            }

            return accion switch
            {
                Accion.Ver => permiso.PuedeVer,
                Accion.Crear => permiso.PuedeCrear,
                Accion.Editar => permiso.PuedeEditar,
                Accion.Eliminar => permiso.PuedeEliminar,
                Accion.Exportar => permiso.PuedeExportar,
                _ => false
            };
        }

        public static string ClaseRol(string rol)
        {
            return rol switch
            {
                Roles.Admin => "admin",
                Roles.Administracion => "administracion",
                Roles.Soporte => "soporte",
                _ => "usuario"
            };
        }

        // se guarda con el SaveChanges de quien la llama
        private async Task RegistrarBitacora(string accion, string descripcion)
        {
            var autor = await _context.UsuariosSistema
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.IdUsuario == IdUsuarioActual);

            _context.BitacoraUsuarios.Add(new BitacoraUsuario
            {
                IdUsuario = autor?.IdUsuario,
                NombreUsuario = autor?.NombreUsuario,
                NombreCompleto = autor?.NombreCompleto,
                Correo = autor?.Correo,
                Modulo = "Cuenta",
                Accion = accion,
                Descripcion = descripcion,
                FechaHora = DateTime.Now
            });
        }

        private Task<int> ContarTicketsEnCursoAsync(string nombre)
        {
            return _context.Tickets.CountAsync(t => t.Activo && t.Estatus == "En curso" && t.Sistema.Trim() == nombre);
        }

        private static string MensajeTicketsEnCurso(string accion, string nombre, int enCurso)
        {
            return $"No se puede {accion} {nombre}: tiene {enCurso} {(enCurso == 1 ? "ticket" : "tickets")} en curso.";
        }

        private void LimpiarDatosUsuario()
        {
            UsuarioForm.NombreCompleto = UsuarioForm.NombreCompleto?.Trim() ?? "";
            UsuarioForm.NombreUsuario = UsuarioForm.NombreUsuario?.Trim() ?? "";
            UsuarioForm.Correo = UsuarioForm.Correo?.Trim() ?? "";
            UsuarioForm.Rol = UsuarioForm.Rol?.Trim() ?? "";
            UsuarioForm.PasswordTemporal = UsuarioForm.PasswordTemporal?.Trim() ?? "";
        }

        private IActionResult ErrorNuevoUsuario(string mensaje)
        {
            TempData["Error"] = mensaje;
            TempData["AbrirModalNuevoUsuario"] = "true";
            return RedirectToPage();
        }

        // regresa lo que se escribio para volver a abrir el modal con esos datos
        private IActionResult ErrorEditar(string mensaje)
        {
            TempData["Error"] = mensaje;
            TempData["EditarUsuarioConError"] = JsonSerializer.Serialize(new
            {
                UsuarioForm.IdUsuario,
                UsuarioForm.NombreCompleto,
                UsuarioForm.NombreUsuario,
                UsuarioForm.Correo,
                UsuarioForm.Rol,
                UsuarioForm.Activo
            });
            return RedirectToPage();
        }

        public class UsuarioInput
        {
            public int IdUsuario { get; set; }
            public string NombreCompleto { get; set; } = string.Empty;
            public string NombreUsuario { get; set; } = string.Empty;
            public string Correo { get; set; } = string.Empty;
            public string Rol { get; set; } = string.Empty;
            public string PasswordTemporal { get; set; } = string.Empty;
            public bool Activo { get; set; } = true;
        }
    }
}
