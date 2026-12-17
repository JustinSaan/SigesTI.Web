using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SigesTI.Web.Data;
using SigesTI.Web.Seguridad;
using SigesTI.Web.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

using PersonalModel = SigesTI.Web.Models.Personal;

namespace SigesTI.Web.Pages.Actividades
{
    [Modulo(Modulos.ReporteTickets)]
    public class ReporteTicketsModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public ReporteTicketsModel(ApplicationDbContext context)
        {
            _context = context;
        }

        public IList<Ticket> ListaTickets { get; set; } = new List<Ticket>();
        public IList<Cliente> ListaClientes { get; set; } = new List<Cliente>();
        public IList<PersonalModel> ListaEjecutivosSoporte { get; set; } = new List<PersonalModel>();
        // categorias habilitadas; el combo solo muestra las del sistema elegido
        public List<CategoriaTicket> Categorias { get; set; } = new List<CategoriaTicket>();
        // catalogo completo, se usa para los colores de los tickets
        public IList<SistemaTicket> Sistemas { get; set; } = new List<SistemaTicket>();

        // los que se pueden elegir al registrar un ticket
        public IEnumerable<SistemaTicket> SistemasParaElegir => Sistemas.Where(s => s.DisponibleEnTickets);

        // columnas de los indicadores y opciones del filtro: los que se pueden elegir
        // mas los que tienen tickets ese dia aunque ya esten deshabilitados o eliminados
        public List<SistemaTicket> SistemasDelReporte { get; set; } = new List<SistemaTicket>();
        public IEnumerable<SistemaTicket> SistemasExternos => SistemasDelReporte.Where(s => !s.Interno);
        public IEnumerable<SistemaTicket> SistemasInternos => SistemasDelReporte.Where(s => s.Interno);

        public IndicadoresTicketsDto IndicadoresDia { get; set; } = new IndicadoresTicketsDto();
        public IndicadoresTicketsDto IndicadoresSeguimiento { get; set; } = new IndicadoresTicketsDto();
        public IList<ConcentradoSistemaDto> ConcentradoSistemas { get; set; } = new List<ConcentradoSistemaDto>();
        public ConcentradoSistemaDto ConcentradoTotal { get; set; } = new ConcentradoSistemaDto();

        [BindProperty(SupportsGet = true)]
        public DateTime? FechaReporte { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? FiltroSistema { get; set; }

        // busca por numero de ticket, nombre o clave de cliente en todas las fechas
        [BindProperty(SupportsGet = true)]
        public string? Busqueda { get; set; }

        public bool EnBusqueda => !string.IsNullOrWhiteSpace(Busqueda);

        // vista aparte para revisar los tickets de un mes (yyyy-MM), no entra al reporte
        [BindProperty(SupportsGet = true)]
        public string? Mes { get; set; }

        public DateTime? MesElegido { get; set; }
        public IList<Ticket> TicketsDelMes { get; set; } = new List<Ticket>();

        private Dictionary<string, string> _clavesPorNombre = new Dictionary<string, string>();

        public async Task OnGetAsync()
        {
            await CargarAsync();

            if (DateTime.TryParseExact(Mes, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var inicioMes))
            {
                MesElegido = inicioMes;
                var finMes = inicioMes.AddMonths(1);
                TicketsDelMes = await _context.Tickets.AsNoTracking()
                    .Where(t => t.Activo && t.FechaEntrada >= inicioMes && t.FechaEntrada < finMes)
                    .OrderByDescending(t => t.FechaEntrada)
                    .ToListAsync();
            }
        }

        // es POST para poder mandar los puntos relevantes escritos
        [Permiso(Accion.Exportar)]
        public async Task<IActionResult> OnPostPdfAsync(string? puntosRelevantes)
        {
            await CargarAsync();

            byte[] pdf = ReporteTicketsPdf.Generar(this, puntosRelevantes);

            return File(pdf, "application/pdf", $"ReporteDiarioDeTickets_{DateTime.Now:dd-MM-yyyy}.pdf");
        }

        private async Task CargarAsync()
        {
            FechaReporte ??= DateTime.Today;
            FiltroSistema = FiltroSistema?.Trim();
            Sistemas = await CargarSistemasAsync();

            var clientes = await _context.Clientes.AsNoTracking().ToListAsync();
            ListaClientes = clientes.Where(c => c.Activo).ToList();
            _clavesPorNombre = clientes
                .GroupBy(c => c.Nombre.Trim().ToUpper())
                .ToDictionary(g => g.Key, g => g.First().Clave);
            ListaEjecutivosSoporte = await _context.Personal
                .Where(p => p.Activo && p.Area == "Soporte Técnico")
                .ToListAsync();
            Categorias = await _context.CategoriasTicket
                .Include(c => c.Subcategorias)
                .AsNoTracking()
                .Where(c => c.Activo && c.IdSistema != null)
                .OrderBy(c => c.Nombre)
                .ToListAsync();

            var inicioDia = FechaReporte.Value.Date;
            var finDia = inicioDia.AddDays(1);

            // tickets que se ven en la fecha consultada:
            var query = _context.Tickets
                .Where(t => t.Activo && (
                    // 1. los que entraron ese dia
                    (t.FechaEntrada >= inicioDia && t.FechaEntrada < finDia) ||

                    // 2. los que se solucionaron ese dia, sin importar cuando entraron
                    (t.FechaSolucion.HasValue && t.FechaSolucion.Value >= inicioDia && t.FechaSolucion.Value < finDia) ||

                    // 3. los que entraron antes y ese dia seguian en curso
                    (t.FechaEntrada < inicioDia && (
                        t.Estatus == "En curso" ||
                        (t.FechaSolucion.HasValue && t.FechaSolucion.Value >= finDia)
                    ))
                ));

            var sistemasUsados = await query.Select(t => t.Sistema).Distinct().ToListAsync();
            sistemasUsados.Add(FiltroSistema);
            SistemasDelReporte = ArmarSistemasDelReporte(sistemasUsados);

            ListaTickets = await FiltrarPorSistema(query)
                .OrderByDescending(t => t.Estatus == "En curso")
                .ThenByDescending(t => t.FechaEntrada)
                .ToListAsync();

            var ticketsDelDia = ListaTickets
                .Where(t => t.FechaEntrada >= inicioDia && t.FechaEntrada < finDia)
                .ToList();

            var ticketsSeguimiento = ListaTickets
                .Where(t => t.FechaEntrada < inicioDia)
                .ToList();

            IndicadoresDia = CalcularMetricas(ticketsDelDia);
            IndicadoresSeguimiento = CalcularMetricas(ticketsSeguimiento);
            ConcentradoSistemas = CalcularConcentrado(ListaTickets, inicioDia);
            ConcentradoTotal = new ConcentradoSistemaDto
            {
                Sistema = "TOTAL",
                Total = ConcentradoSistemas.Sum(c => c.Total),
                Incidencias = ConcentradoSistemas.Sum(c => c.Incidencias),
                Servicios = ConcentradoSistemas.Sum(c => c.Servicios),
                Otros = ConcentradoSistemas.Sum(c => c.Otros),
                Telefono = ConcentradoSistemas.Sum(c => c.Telefono),
                Correo = ConcentradoSistemas.Sum(c => c.Correo),
                Interno = ConcentradoSistemas.Sum(c => c.Interno),
                TiempoForma = ConcentradoSistemas.Sum(c => c.TiempoForma),
                CerradosAtrasados = ConcentradoSistemas.Sum(c => c.CerradosAtrasados),
                EnCurso = ConcentradoSistemas.Sum(c => c.EnCurso)
            };

            // con busqueda los indicadores y graficas siguen siendo del dia, solo el detalle cambia
            if (EnBusqueda)
            {
                ListaTickets = await BuscarTicketsAsync(Busqueda!.Trim(), clientes);
            }
        }

        private Task<List<SistemaTicket>> CargarSistemasAsync()
        {
            return _context.SistemasTicket.AsNoTracking()
                .OrderBy(s => s.Orden).ThenBy(s => s.Nombre)
                .ToListAsync();
        }

        private List<SistemaTicket> ArmarSistemasDelReporte(IEnumerable<string?> usados)
        {
            var nombres = usados
                .Select(n => (n ?? "").Trim().ToUpper())
                .Where(n => n != "")
                .Distinct()
                .ToList();

            // los que se pueden elegir mas los que ya se usaron aunque esten deshabilitados
            var lista = Sistemas
                .Where(s => s.DisponibleEnTickets || nombres.Contains(s.Nombre.ToUpper()))
                .ToList();

            // los que ya no estan en el catalogo van al final, en gris
            foreach (var nombre in nombres.OrderBy(n => n))
            {
                if (SistemaTicket.Buscar(Sistemas, nombre) == null)
                    lista.Add(new SistemaTicket { Nombre = nombre });
            }

            return lista;
        }

        private IQueryable<Ticket> FiltrarPorSistema(IQueryable<Ticket> query)
        {
            if (!string.IsNullOrEmpty(FiltroSistema))
            {
                return query.Where(t => t.Sistema == FiltroSistema);
            }

            return query;
        }

        // tambien encuentra los tickets por la clave o el nombre del cliente del catalogo
        private async Task<List<Ticket>> BuscarTicketsAsync(string termino, List<Cliente> clientes)
        {
            var terminoMayus = termino.ToUpper();
            var nombresCoinciden = clientes
                .Where(c => c.Clave.ToUpper().Contains(terminoMayus) || c.Nombre.ToUpper().Contains(terminoMayus))
                .Select(c => c.Nombre)
                .ToList();

            var query = _context.Tickets.Where(t => t.Activo && (
                t.NumeroTicket.Contains(termino) ||
                t.Cliente.Contains(termino) ||
                nombresCoinciden.Contains(t.Cliente)));

            return await FiltrarPorSistema(query)
                .OrderByDescending(t => t.FechaEntrada)
                .Take(300)
                .ToListAsync();
        }

        public string ClaveCliente(string? nombreCliente)
        {
            var nombre = (nombreCliente ?? "").Trim().ToUpper();
            return _clavesPorNombre.TryGetValue(nombre, out var clave) ? clave : "";
        }

        // si el sistema ya no esta en el catalogo se ve gris
        public string ClaseSistema(string? sistema)
        {
            return SistemaTicket.Buscar(Sistemas, sistema)?.ClaseCss ?? "badge-sistema-otro";
        }

        // si ya se cerro se ve Cerrado aunque se consulte una fecha anterior al cierre
        public string EstatusActual(Ticket ticket)
        {
            return ticket.Estatus == "Cerrado" ? "Cerrado" : "En curso";
        }

        private List<ConcentradoSistemaDto> CalcularConcentrado(IList<Ticket> tickets, DateTime inicioDia)
        {
            return tickets
                .GroupBy(t => string.IsNullOrWhiteSpace(t.Sistema) ? "SIN SISTEMA" : t.Sistema.Trim().ToUpper())
                .Select(g => new ConcentradoSistemaDto
                {
                    Sistema = g.Key,
                    Total = g.Count(),
                    Incidencias = g.Count(t => t.Tipo == "Incidencia"),
                    Servicios = g.Count(t => t.Tipo == "Servicio"),
                    Otros = g.Count(t => t.Tipo != "Incidencia" && t.Tipo != "Servicio"),
                    Telefono = g.Count(t => t.Origen == "Llamada"),
                    Correo = g.Count(t => t.Origen == "Correo"),
                    Interno = g.Count(t => t.Origen == "Interno"),
                    // en tiempo = se cerro y entro el mismo dia consultado, atrasado = entro antes
                    TiempoForma = g.Count(t => EstatusActual(t) == "Cerrado" && t.FechaEntrada.Date == inicioDia),
                    CerradosAtrasados = g.Count(t => EstatusActual(t) == "Cerrado" && t.FechaEntrada.Date < inicioDia),
                    EnCurso = g.Count(t => EstatusActual(t) == "En curso")
                })
                .OrderByDescending(c => c.Total)
                .ToList();
        }

        // el Admin edita todo, los demas solo sus tickets mientras no esten cerrados
        private bool PuedeEditar(Ticket ticket)
        {
            string rol = HttpContext.Session.GetString("Rol") ?? "";
            if (rol == Roles.Admin) return true;

            string usuario = HttpContext.Session.GetString("Usuario") ?? "";
            string nombreCompleto = HttpContext.Session.GetString("NombreCompleto") ?? "";
            bool esMio = ticket.Ejecutivo.Equals(usuario, StringComparison.OrdinalIgnoreCase)
                      || ticket.Ejecutivo.Equals(nombreCompleto, StringComparison.OrdinalIgnoreCase);

            return esMio && ticket.Estatus != "Cerrado";
        }

        private IndicadoresTicketsDto CalcularMetricas(List<Ticket> tickets)
        {
            return new IndicadoresTicketsDto
            {
                Total = tickets.Count,
                Servicio = tickets.Count(t => t.Tipo == "Servicio"),
                Incidencia = tickets.Count(t => t.Tipo == "Incidencia"),
                Ajuste = tickets.Count(t => t.Tipo == "Ajuste"),
                Mejora = tickets.Count(t => t.Tipo == "Mejora"),

                PorSistema = SistemasDelReporte.ToDictionary(
                    s => s.Nombre,
                    s => tickets.Count(t => s.Nombre.Equals((t.Sistema ?? "").Trim(), StringComparison.OrdinalIgnoreCase)),
                    StringComparer.OrdinalIgnoreCase),

                Llamada = tickets.Count(t => t.Origen == "Llamada"),
                Correo = tickets.Count(t => t.Origen == "Correo"),
                EscaladoDesarrollo = tickets.Count(t => t.Escalado && t.AreaEscalada == "Desarrollo"),
                EscaladoConsultoria = tickets.Count(t => t.Escalado && t.AreaEscalada == "Consultoría"),
                EscaladoVentas = tickets.Count(t => t.Escalado && t.AreaEscalada == "Ventas"),
                EscaladoCobranza = tickets.Count(t => t.Escalado && t.AreaEscalada == "Cobranza"),
                Cerrado = tickets.Count(t => EstatusActual(t) == "Cerrado"),
                EnCurso = tickets.Count(t => EstatusActual(t) == "En curso")
            };
        }

        public async Task<JsonResult> OnGetContactosPorClienteAsync(int clienteId)
        {
            var contactos = await _context.ContactosCliente
                .Where(c => c.ClienteId == clienteId && c.Activo)
                .Select(c => new { c.NombreContacto, c.Correo })
                .ToListAsync();

            return new JsonResult(contactos);
        }

        // el folio son 4 digitos y no se puede repetir
        private static bool FolioValido(string numero) =>
            System.Text.RegularExpressions.Regex.IsMatch(numero, @"^\d{4}$");

        private Task<bool> FolioExisteAsync(string numero) =>
            _context.Tickets.AnyAsync(t => t.Activo && t.NumeroTicket == numero);

        public async Task<JsonResult> OnGetExisteTicketAsync(string? numero)
        {
            return new JsonResult(new { existe = await FolioExisteAsync((numero ?? "").Trim()) });
        }

        // deja la categoria y subcategoria como estan en el catalogo del sistema; si son nuevas se agregan.
        // "error " y "Error" son la misma, se queda la que ya existia
        private async Task AsignarCategoriaAsync(Ticket ticket, string? categoria, string? subcategoria)
        {
            var nombre = CategoriaTicket.Normalizar(categoria);
            var nombreSub = CategoriaTicket.Normalizar(subcategoria);

            // sin categoria no puede haber subcategoria
            ticket.Categoria = nombre == "" ? null : nombre;
            ticket.Subcategoria = nombre == "" || nombreSub == "" ? null : nombreSub;
            if (ticket.Categoria == null) return;

            // si el sistema ya se elimino, el ticket solo conserva el texto
            var sistema = await _context.SistemasTicket.FirstOrDefaultAsync(s => s.Nombre == ticket.Sistema);
            if (sistema == null) return;

            var existente = await _context.CategoriasTicket
                .Include(c => c.Subcategorias)
                .FirstOrDefaultAsync(c => c.IdSistema == sistema.IdSistema && c.Nombre.ToLower() == nombre.ToLower());
            if (existente == null)
            {
                existente = new CategoriaTicket { Nombre = nombre, IdSistema = sistema.IdSistema };
                _context.CategoriasTicket.Add(existente);
            }
            ticket.Categoria = existente.Nombre;

            if (ticket.Subcategoria == null) return;

            var sub = existente.Subcategorias.FirstOrDefault(s => s.Nombre.Equals(nombreSub, StringComparison.OrdinalIgnoreCase));
            if (sub == null)
            {
                sub = new SubcategoriaTicket { Nombre = nombreSub };
                existente.Subcategorias.Add(sub);
            }
            ticket.Subcategoria = sub.Nombre;
        }

        // alta rapida de cliente desde el modal de ticket nuevo, con su primer usuario
        [Permiso(Accion.Crear)]
        public async Task<JsonResult> OnPostCrearClienteAsync(string? Clave, string? Nombre, string? NombreContacto, string? Correo)
        {
            var clave = Cliente.NormalizarClave(Clave);
            var nombre = (Nombre ?? "").Trim();
            var usuario = (NombreContacto ?? "").Trim();
            var correo = (Correo ?? "").Trim();

            if (clave == "" || nombre == "" || usuario == "" || correo == "")
                return new JsonResult(new { success = false, message = "Llena todos los campos." });

            if (await _context.Clientes.AnyAsync(c => c.Activo && c.Clave == clave))
                return new JsonResult(new { success = false, message = $"Ya existe un cliente con la clave {clave}." });

            var cliente = new Cliente { Clave = clave, Nombre = nombre, Activo = true };
            cliente.Contactos.Add(new ContactoCliente { NombreContacto = usuario, Correo = correo, Activo = true });
            _context.Clientes.Add(cliente);
            await _context.SaveChangesAsync();

            return new JsonResult(new { success = true, id = cliente.Id, clave, nombre, usuario, correo });
        }

        // usuario nuevo de un cliente que ya existe
        [Permiso(Accion.Crear)]
        public async Task<JsonResult> OnPostCrearContactoAsync(int ClienteId, string? NombreContacto, string? Correo)
        {
            var usuario = (NombreContacto ?? "").Trim();
            var correo = (Correo ?? "").Trim();

            if (usuario == "" || correo == "")
                return new JsonResult(new { success = false, message = "Llena todos los campos." });

            if (await _context.ContactosCliente.AnyAsync(c => c.ClienteId == ClienteId && c.Activo && c.NombreContacto == usuario))
                return new JsonResult(new { success = false, message = $"{usuario} ya está registrado en este cliente." });

            _context.ContactosCliente.Add(new ContactoCliente { ClienteId = ClienteId, NombreContacto = usuario, Correo = correo, Activo = true });
            await _context.SaveChangesAsync();

            return new JsonResult(new { success = true, usuario, correo });
        }

        [Permiso(Accion.Crear)]
        public async Task<IActionResult> OnPostCrearTicketAsync(
            string NumeroTicket, DateTime? FechaEntrada, string Hora, string Origen,
            int ClienteId, string? Reporto,
            string Ejecutivo, string Sistema, string Tipo, string Estatus, string? Categoria, string? Subcategoria,
            string? Escalado, string? AreaEscalada, string? Descripcion,
            string? Comentarios, string? Solucion, DateTime? FechaSolucion)
        {
            // por si se salta la validacion del navegador
            NumeroTicket = (NumeroTicket ?? "").Trim();
            var cliente = await _context.Clientes.FindAsync(ClienteId);
            bool seEscala = Escalado == "true" || Escalado == "1";

            string? error = !FolioValido(NumeroTicket) ? "El número de ticket debe tener 4 dígitos."
                : await FolioExisteAsync(NumeroTicket) ? $"Ya existe un ticket con el número {NumeroTicket}."
                : cliente == null || new[] { Reporto, Ejecutivo, Sistema, Categoria, Descripcion, Comentarios, Solucion }.Any(string.IsNullOrWhiteSpace)
                    || (seEscala && string.IsNullOrWhiteSpace(AreaEscalada)) ? "Faltan datos del ticket, no se guardó."
                : null;
            if (error != null)
            {
                TempData["MensajeError"] = error;
                return RedirectToPage(new { fechaReporte = FechaReporte?.ToString("yyyy-MM-dd") });
            }

            try
            {
                DateTime fechaEntradaFinal = FechaEntrada?.Date ?? DateTime.Today;

                var nuevoTicket = new Ticket
                {
                    FechaEntrada = fechaEntradaFinal,
                    Hora = string.IsNullOrEmpty(Hora) ? DateTime.Now.ToString("hh:mm tt") : Hora,
                    NumeroTicket = NumeroTicket,
                    Cliente = cliente!.Nombre,
                    Ejecutivo = Ejecutivo,
                    Reporto = Reporto!.Trim(),
                    Estatus = Estatus,
                    Sistema = Sistema.Trim(),
                    Tipo = Tipo,
                    Origen = Origen,
                    Descripcion = Descripcion,
                    Comentarios = Comentarios,
                    Solucion = Solucion,
                    Escalado = seEscala,
                    AreaEscalada = seEscala ? AreaEscalada : null,
                    FechaSolucion = (Estatus == "Cerrado") ? (FechaSolucion?.Date ?? DateTime.Today) : null,
                    FechaUltimaModificacion = DateTime.Now,
                    Activo = true
                };

                await AsignarCategoriaAsync(nuevoTicket, Categoria, Subcategoria);
                _context.Tickets.Add(nuevoTicket);
                await _context.SaveChangesAsync();

                TempData["MensajeExito"] = "El ticket fue registrado correctamente.";
                return RedirectToPage(new { fechaReporte = fechaEntradaFinal.ToString("yyyy-MM-dd") });
            }
            catch (Exception)
            {
                TempData["MensajeError"] = "Ocurrió un error al intentar guardar el ticket.";
                return RedirectToPage(new { fechaReporte = FechaReporte?.ToString("yyyy-MM-dd") });
            }
        }

        [Permiso(Accion.Editar)]
        public async Task<IActionResult> OnPostActualizarTicketAsync(
            int TicketId, DateTime? FechaEntrada, string? Hora, string Cliente, string Reporto, string Ejecutivo,
            string Sistema, string Tipo, string Estatus, string? Categoria, string? Subcategoria, string Escalado,
            string? AreaEscalada, DateTime? FechaSolucion, string? Descripcion,
            string? Comentarios, string? Solucion)
        {
            DateTime fechaRedireccion = FechaReporte ?? DateTime.Today;

            try
            {
                var ticket = await _context.Tickets.FindAsync(TicketId);
                if (ticket != null && !PuedeEditar(ticket))
                {
                    TempData["MensajeError"] = "No tienes permiso para modificar este ticket.";
                }
                else if (ticket != null)
                {
                    bool seEscala = Escalado == "true" || Escalado == "1";

                    if (FechaEntrada.HasValue)
                    {
                        ticket.FechaEntrada = FechaEntrada.Value.Date;
                    }

                    if (!string.IsNullOrEmpty(Hora)) ticket.Hora = Hora;

                    ticket.Cliente = Cliente;
                    ticket.Reporto = Reporto;
                    ticket.Ejecutivo = Ejecutivo;
                    ticket.Sistema = Sistema.Trim();
                    ticket.Tipo = Tipo;
                    await AsignarCategoriaAsync(ticket, Categoria, Subcategoria);
                    ticket.Estatus = Estatus;
                    ticket.Escalado = seEscala;
                    ticket.AreaEscalada = seEscala ? AreaEscalada : null;

                    // la fecha de solucion solo existe si esta Cerrado
                    if (Estatus == "Cerrado")
                    {
                        ticket.FechaSolucion = FechaSolucion?.Date ?? ticket.FechaSolucion?.Date ?? DateTime.Today;
                    }
                    else
                    {
                        ticket.FechaSolucion = null;
                    }

                    ticket.Descripcion = Descripcion;
                    ticket.Comentarios = Comentarios;
                    ticket.Solucion = Solucion;
                    ticket.FechaUltimaModificacion = DateTime.Now;

                    await _context.SaveChangesAsync();
                    TempData["MensajeExito"] = "El ticket se actualizó correctamente.";
                }
            }
            catch (Exception)
            {
                TempData["MensajeError"] = "Ocurrió un problema al actualizar el ticket.";
            }

            return RedirectToPage(new { fechaReporte = fechaRedireccion.ToString("yyyy-MM-dd"), mes = Mes });
        }

        public class ConcentradoSistemaDto
        {
            public string Sistema { get; set; } = string.Empty;
            public int Total { get; set; }
            public int Incidencias { get; set; }
            public int Servicios { get; set; }
            public int Otros { get; set; }
            public int Telefono { get; set; }
            public int Correo { get; set; }
            public int Interno { get; set; }
            public int TiempoForma { get; set; }
            public int CerradosAtrasados { get; set; }
            public int EnCurso { get; set; }

            // porcentaje de cerrados que se atendieron el mismo dia
            public int? PorcentajeEnTiempo
            {
                get
                {
                    int cerrados = TiempoForma + CerradosAtrasados;
                    return cerrados == 0 ? null : (int)Math.Round(TiempoForma * 100.0 / cerrados);
                }
            }
        }

        public class IndicadoresTicketsDto
        {
            public int Total { get; set; }
            public int Servicio { get; set; }
            public int Incidencia { get; set; }
            public int Ajuste { get; set; }
            public int Mejora { get; set; }

            public Dictionary<string, int> PorSistema { get; set; } = new();
            public int Llamada { get; set; }
            public int Correo { get; set; }
            public int EscaladoDesarrollo { get; set; }
            public int EscaladoConsultoria { get; set; }
            public int EscaladoVentas { get; set; }
            public int EscaladoCobranza { get; set; }
            public int Cerrado { get; set; }
            public int EnCurso { get; set; }
        }
    }
}