using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SigesTI.Web.Data;
using SigesTI.Web.Seguridad;
using SigesTI.Web.Models;
using SigesTI.Web.Pages.Shared;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SigesTI.Web.Pages.Actividades
{
    [Modulo(Modulos.Indicadores)]
    public class IndicadoresModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public IndicadoresModel(ApplicationDbContext context)
        {
            _context = context;
        }

        [BindProperty(SupportsGet = true)]
        public DateTime? FechaInicio { get; set; }

        [BindProperty(SupportsGet = true)]
        public DateTime? FechaFin { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? FiltroOrigen { get; set; }

        // mes contra el que se compara en la comparativa mensual ("2026-09"), vacio = el mes anterior
        [BindProperty(SupportsGet = true)]
        public string? CompararCon { get; set; }

        [BindProperty]
        public string? Observaciones { get; set; }

        public IndicadoresViewModel Indicadores { get; set; } = new();
        public List<SistemaTicket> Sistemas { get; set; } = new();

        // todas las graficas personalizadas (para el catalogo) y las activas ya calculadas
        public List<GraficaPersonalizada> GraficasGuardadas { get; set; } = new();
        public List<GraficaCalculada> GraficasExtra { get; set; } = new();

        public string Periodo => $"{FechaInicio:dd/MM/yyyy} – {FechaFin:dd/MM/yyyy}";

        // cuantos clientes salen en la grafica de mas frecuentes
        private const int MaximoClientes = 5;
        // con menos tickets no cuenta como frecuente, asi no entran empates de 1 ticket
        private const int MinimoTicketsCliente = 2;
        private static readonly string[] NombresMeses = { "Ene", "Feb", "Mar", "Abr", "May", "Jun", "Jul", "Ago", "Sep", "Oct", "Nov", "Dic" };
        private static readonly string[] MesesCompletos = { "Enero", "Febrero", "Marzo", "Abril", "Mayo", "Junio", "Julio", "Agosto", "Septiembre", "Octubre", "Noviembre", "Diciembre" };

        // dias que tardo en cerrarse un ticket, con su color de verde a rojo
        private static readonly (string Nombre, int Hasta, string Color)[] RangosResolucion =
        {
            ("Mismo día", 0, "#10B981"), ("1 día", 1, "#0D9488"), ("2 a 3 días", 3, "#D97706"),
            ("4 a 7 días", 7, "#EA580C"), ("Más de 7 días", int.MaxValue, "#DC2626")
        };
        // los que tardaron mas dias que estos no entran en el promedio principal
        private const int MaximoDiasPromedio = 7;
        private static readonly string[] RangosConTickets = { "4 a 7 días", "Más de 7 días" };
        private static readonly string[] TiposConTickets = { "Incidencia", "Mejora" };

        // este tipo de tarea no cuenta como servicio interno
        private const string TipoTareaExterno = "Externo";

        // las mismas areas del formulario de Reporte de Tickets
        private static readonly string[] AreasEscalamiento = { "Desarrollo", "Consultoría", "Ventas", "Cobranza" };

        // datos de las graficas, son los mismos en pantalla y en el PDF

        private static readonly Dictionary<string, string> ColoresFijos = new()
        {
            ["Servicio"] = "#0284C7", ["Incidencia"] = "#DC2626", ["Ajuste"] = "#D97706", ["Mejora"] = "#059669",
            ["Llamada"] = "#0284C7", ["Correo"] = "#059669", ["Interno"] = "#7C3AED",
            ["Desarrollo"] = "#7C3AED", ["Consultoría"] = "#0891B2", ["Ventas"] = "#059669", ["Cobranza"] = "#D97706"
        };
        private static readonly string[] Paleta = { "#2563EB", "#DB2777", "#0D9488", "#EA580C", "#9333EA", "#64748B" };
        private static readonly string[] ColoresClientes = { "#0284C7", "#7C3AED", "#059669", "#EA580C", "#DB2777" };

        public const string ColorInternos = "#7C3AED";
        public const string ColorExternos = "#0284C7";
        public const string ColorEscalados = "#7C3AED";

        // cada sistema con su color del catalogo, gris si ya no existe
        public List<ParteGrafica> PartesSistemas => Indicadores.TicketsPorSistema
            .Select(s =>
            {
                var catalogo = Sistemas.FirstOrDefault(c => c.Nombre.ToUpper() == s.Key);
                return new ParteGrafica(s.Key, s.Value, catalogo?.ColorFondo ?? "#64748B", catalogo?.ColorTexto);
            })
            .ToList();

        public List<ParteGrafica> PartesTipos => Partes(Indicadores.TicketsPorTipo);
        // una columna de llamadas y otra de correos por periodo
        public List<SerieGrafica> SeriesOrigen => new()
        {
            new("Llamada", ColoresFijos["Llamada"], "#FFFFFF", Indicadores.LlamadasPorFecha),
            new("Correo", ColoresFijos["Correo"], "#FFFFFF", Indicadores.CorreosPorFecha)
        };
        // el radar siempre muestra las cuatro areas aunque tengan 0
        public List<ParteGrafica> PartesEscalados => AreasEscalamiento
            .Union(Indicadores.EscaladosPorArea.Keys)
            .Select(area => new ParteGrafica(area, Indicadores.EscaladosPorArea.GetValueOrDefault(area), ColoresFijos.GetValueOrDefault(area, ColorEscalados)))
            .ToList();

        // comparativa mensual: recibidos y cerrados de cada mes
        public List<SerieGrafica> SeriesMensuales => new()
        {
            new("Recibidos", ColorExternos, "#FFFFFF", Indicadores.RecibidosPorMes),
            new("Cerrados", "#10B981", "#FFFFFF", Indicadores.CerradosPorMes)
        };

        public List<ParteGrafica> PartesResolucion => RangosResolucion
            .Select(r => new ParteGrafica(r.Nombre, Indicadores.ResolucionPorRango.GetValueOrDefault(r.Nombre), r.Color))
            .ToList();

        // promedio sin los de mas de 7 dias, con guion si todos tardaron mas
        public string PromedioResolucion => Indicadores.CerradosEnPromedio == 0 && Indicadores.TotalCerrados > 0
            ? "—"
            : Decimal(Indicadores.PromedioResolucionDias);

        public string UnidadResolucion => Indicadores.PromedioResolucionDias == 1 ? "día" : "días";

        // promedio de todos los cerrados, vacio si ninguno paso de 7 dias
        public string PromedioConTardados => Indicadores.CerradosEnPromedio == Indicadores.TotalCerrados
            ? ""
            : $"{Decimal(Indicadores.PromedioTotalDias)} {(Indicadores.PromedioTotalDias == 1 ? "día" : "días")}";

        // "27 de 31" si se quitaron los de mas de 7 dias
        public string CerradosCalculados => Indicadores.CerradosEnPromedio == Indicadores.TotalCerrados
            ? Indicadores.TotalCerrados.ToString()
            : $"{Indicadores.CerradosEnPromedio} de {Indicadores.TotalCerrados}";

        private static string Decimal(double valor) => valor.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);

        // los que tardaron mas de 3 dias, para la tarjeta
        public int CerradosTardados => Indicadores.ResolucionPorRango.GetValueOrDefault("4 a 7 días") + Indicadores.ResolucionPorRango.GetValueOrDefault("Más de 7 días");

        public double PorcentajeMismoDia => Porcentaje(Indicadores.CerradosEnTiempo, Indicadores.TotalCerrados);

        public List<string> DetalleResolucion
        {
            get
            {
                var lineas = new List<string>
                {
                    // $"{CerradosCalculados} {(Indicadores.TotalCerrados == 1 ? "ticket cerrado" : "tickets cerrados")}",
                    $"{PorcentajeMismoDia}% el mismo día"
                };
                if (PromedioConTardados != "") lineas.AddRange(new[] { "Con los de más de 7 días:", PromedioConTardados });
                return lineas;
            }
        }

        public List<ParteGrafica> PartesClientes => Indicadores.ClientesFrecuentes
            .Select((c, i) => new ParteGrafica(c.Key, c.Value, ColoresClientes[i % ColoresClientes.Length]))
            .ToList();

        public string AvisoClientes => Indicadores.TotalTickets == 0
            ? "Sin tickets en el período"
            : $"Ningún cliente con {MinimoTicketsCliente} tickets o más";

        // internos = tareas programadas sin las Externo, externos = todos los tickets
        public ParteGrafica ParteInternos => new("Servicios internos", Indicadores.ServiciosInternos, ColorInternos);
        public ParteGrafica ParteExternos => new("Servicios externos", Indicadores.TotalTickets, ColorExternos);

        public List<string> DetalleInternos => Indicadores.InternosPorTipo.Any()
            ? Indicadores.InternosPorTipo.Select(t => $"{t.Key}: {t.Value}").ToList()
            : new List<string> { "Sin tareas programadas" };

        public List<string> DetalleExternos => new()
        {
            "Tickets de todos los sistemas",
            $"{Indicadores.TicketsPorSistema.Count} {(Indicadores.TicketsPorSistema.Count == 1 ? "sistema atendido" : "sistemas atendidos")}"
        };

        private static List<ParteGrafica> Partes(Dictionary<string, int> datos)
        {
            return datos
                .Select((d, i) => new ParteGrafica(d.Key, d.Value, ColoresFijos.TryGetValue(d.Key, out var color) ? color : Paleta[i % Paleta.Length]))
                .ToList();
        }

        public async Task OnGetAsync()
        {
            await CargarAsync();
        }

        // es POST para poder mandar las observaciones escritas

        [Permiso(Accion.Exportar)]
        public async Task<IActionResult> OnPostPdfAsync()
        {
            await CargarAsync();
            DateTime ahora = DateTime.Now;

            byte[] pdf = IndicadoresPdf.Generar(this, ahora);

            return File(pdf, "application/pdf", $"ReporteIndicadoresYMetricas_{ahora:dd-MM-yyyy}.pdf");
        }

        private async Task CargarAsync()
        {
            // por defecto el mes actual
            var hoy = DateTime.Today;
            FechaInicio = (FechaInicio ?? new DateTime(hoy.Year, hoy.Month, 1)).Date;
            FechaFin = (FechaFin ?? FechaInicio.Value.AddMonths(1).AddDays(-1)).Date;

            if (FechaFin < FechaInicio)
            {
                (FechaInicio, FechaFin) = (FechaFin, FechaInicio);
            }

            var desde = FechaInicio.Value;
            var hasta = FechaFin.Value.AddDays(1);

            var queryTickets = _context.Tickets
                .AsNoTracking()
                .Where(t => t.Activo);

            if (!string.IsNullOrWhiteSpace(FiltroOrigen))
            {
                queryTickets = queryTickets.Where(t => t.Origen == FiltroOrigen);
            }

            var tickets = await queryTickets.Where(t => t.FechaEntrada >= desde && t.FechaEntrada < hasta).ToListAsync();
            Sistemas = await _context.SistemasTicket.AsNoTracking().OrderBy(s => s.Orden).ThenBy(s => s.Nombre).ToListAsync();

            Indicadores.TotalTickets = tickets.Count;
            Indicadores.TotalCerrados = tickets.Count(t => t.Estatus == "Cerrado");
            Indicadores.TotalEnCurso = Indicadores.TotalTickets - Indicadores.TotalCerrados;

            // en tiempo = se cerro el mismo dia que entro
            Indicadores.CerradosEnTiempo = tickets.Count(t => t.Estatus == "Cerrado"
                && (!t.FechaSolucion.HasValue || t.FechaSolucion.Value.Date <= t.FechaEntrada.Date));
            Indicadores.CerradosRetrasados = Indicadores.TotalCerrados - Indicadores.CerradosEnTiempo;
            Indicadores.PorcentajeEficiencia = Porcentaje(Indicadores.TotalCerrados, Indicadores.TotalTickets);

            Indicadores.TotalLlamadas = tickets.Count(t => t.Origen == "Llamada");
            Indicadores.TotalCorreos = tickets.Count(t => t.Origen == "Correo");
            Indicadores.TotalInternos = tickets.Count(t => t.Origen == "Interno");

            // se agrupa por dia (hasta 2 semanas), por semana (hasta 2 meses) o por mes
            int dias = (hasta - desde).Days;
            var periodos = new List<(DateTime Inicio, DateTime Fin, string Etiqueta)>();

            if (dias <= 14)
            {
                for (var dia = desde; dia < hasta; dia = dia.AddDays(1))
                {
                    periodos.Add((dia, dia.AddDays(1), dia.ToString("dd/MM")));
                }
                Indicadores.AgrupacionEntrada = "Tickets por día";
            }
            else if (dias <= 62)
            {
                // "Semana 1" y abajo sus dias: "01 al 07 oct"
                int numero = 1;
                for (var inicio = desde; inicio < hasta; inicio = inicio.AddDays(7))
                {
                    var fin = inicio.AddDays(7) < hasta ? inicio.AddDays(7) : hasta;
                    periodos.Add((inicio, fin, $"Semana {numero++}\n{RangoDias(inicio, fin.AddDays(-1))}"));
                }
                Indicadores.AgrupacionEntrada = "Tickets por semana";
            }
            else
            {
                for (var mes = new DateTime(desde.Year, desde.Month, 1); mes < hasta; mes = mes.AddMonths(1))
                {
                    periodos.Add((mes < desde ? desde : mes, mes.AddMonths(1) < hasta ? mes.AddMonths(1) : hasta, $"{NombresMeses[mes.Month - 1]} {mes:yy}"));
                }
                Indicadores.AgrupacionEntrada = "Tickets por mes";
            }

            int Contar(string origen, DateTime inicio, DateTime fin) =>
                tickets.Count(t => t.Origen == origen && t.FechaEntrada >= inicio && t.FechaEntrada < fin);

            Indicadores.FechasEntrada = periodos.Select(p => p.Etiqueta).ToList();
            Indicadores.LlamadasPorFecha = periodos.Select(p => Contar("Llamada", p.Inicio, p.Fin)).ToList();
            Indicadores.CorreosPorFecha = periodos.Select(p => Contar("Correo", p.Inicio, p.Fin)).ToList();

            // por semana: promedio en todo el rango y la semana con menos tickets
            // el minimo solo ve semanas completas, para que una ultima semana corta no lo baje
            if (Indicadores.AgrupacionEntrada == "Tickets por semana")
            {
                var semanas = periodos
                    .Select((p, i) => (Dias: (p.Fin - p.Inicio).Days, Total: Indicadores.LlamadasPorFecha[i] + Indicadores.CorreosPorFecha[i]))
                    .ToList();
                var completas = semanas.Where(s => s.Dias == 7).ToList();
                double promedio = semanas.Sum(s => s.Total) * 7.0 / dias;

                Indicadores.AgrupacionEntrada = $"Tickets promedio por semana: {Math.Round(promedio, MidpointRounding.AwayFromZero)}  ·  " +
                                                $"Mínimo por semana: {(completas.Any() ? completas : semanas).Min(s => s.Total)}";
            }

            // un grupo por cada mes del rango, con los dias que abarca ("01 al 18 nov" si va al corte)
            var meses = new List<(DateTime Inicio, DateTime Fin)>();
            for (var mes = new DateTime(desde.Year, desde.Month, 1); mes < hasta; mes = mes.AddMonths(1))
            {
                meses.Add((mes < desde ? desde : mes, mes.AddMonths(1) < hasta ? mes.AddMonths(1) : hasta));
            }

            // el mes elegido para comparar se agrega completo si queda fuera del rango
            var ticketsMeses = tickets;
            DateTime? comparar = DateTime.TryParseExact(CompararCon, "yyyy-MM", System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var mesElegido) ? mesElegido : null;
            int Indice(DateTime mes) => meses.FindIndex(m => m.Inicio.Year == mes.Year && m.Inicio.Month == mes.Month);

            if (comparar.HasValue && Indice(comparar.Value) < 0)
            {
                var finComparar = comparar.Value.AddMonths(1);
                ticketsMeses = tickets
                    .Concat(await queryTickets.Where(t => t.FechaEntrada >= comparar.Value && t.FechaEntrada < finComparar).ToListAsync())
                    .ToList();
                meses.Add((comparar.Value, finComparar));
                meses = meses.OrderBy(m => m.Inicio).ToList();
            }

            // el año solo sale si es otro que el de la fecha fin
            string NombreMes(DateTime mes) => MesesCompletos[mes.Month - 1] + (mes.Year != FechaFin.Value.Year ? $" {mes.Year}" : "");

            Indicadores.MesesComparativa = meses
                .Select(m => $"{NombreMes(m.Inicio)}\n{RangoDias(m.Inicio, m.Fin.AddDays(-1))}")
                .ToList();
            Indicadores.RecibidosPorMes = meses
                .Select(m => ticketsMeses.Count(t => t.FechaEntrada >= m.Inicio && t.FechaEntrada < m.Fin))
                .ToList();
            Indicadores.CerradosPorMes = meses
                .Select(m => ticketsMeses.Count(t => t.Estatus == "Cerrado" && t.FechaEntrada >= m.Inicio && t.FechaEntrada < m.Fin))
                .ToList();

            // variacion del ultimo mes del rango contra el elegido o contra el anterior
            int iActual = Indice(FechaFin.Value);
            int iAnterior = comparar.HasValue ? Indice(comparar.Value) : iActual - 1;
            var recibidos = Indicadores.RecibidosPorMes;
            if (iAnterior >= 0 && iAnterior != iActual)
            {
                // "64.5% menos tickets (11 vs. 31)" en lugar de un porcentaje negativo
                int actual = recibidos[iActual], anterior = recibidos[iAnterior];
                double variacion = Math.Abs(Porcentaje(actual - anterior, anterior));
                string cambio = actual == anterior ? "mismos tickets"
                    : anterior == 0 ? "sin tickets para comparar"
                    : $"{variacion}% {(actual > anterior ? "más" : "menos")} tickets";
                Indicadores.TituloComparativa = $"{NombreMes(meses[iActual].Inicio)} vs. {NombreMes(meses[iAnterior].Inicio)}: " +
                                                $"{cambio} ({actual} vs. {anterior})";
            }
            else
            {
                Indicadores.TituloComparativa = "Tickets por mes";
            }

            // la fecha de solucion se guarda sin hora, por eso el tiempo va en dias
            // sin fecha de solucion cuenta como el mismo dia, igual que en la eficiencia
            var cerrados = tickets
                .Where(t => t.Estatus == "Cerrado")
                .Select(t => new
                {
                    t.NumeroTicket,
                    Dias = t.FechaSolucion.HasValue ? Math.Max((t.FechaSolucion.Value.Date - t.FechaEntrada.Date).Days, 0) : 0
                })
                .ToList();

            var enPromedio = cerrados.Where(c => c.Dias <= MaximoDiasPromedio).ToList();
            Indicadores.CerradosEnPromedio = enPromedio.Count;
            Indicadores.PromedioResolucionDias = enPromedio.Any() ? Math.Round(enPromedio.Average(c => c.Dias), 1) : 0;
            Indicadores.PromedioTotalDias = cerrados.Any() ? Math.Round(cerrados.Average(c => c.Dias), 1) : 0;

            var porRango = cerrados.GroupBy(c => RangosResolucion.First(r => c.Dias <= r.Hasta).Nombre).ToList();
            Indicadores.ResolucionPorRango = porRango.ToDictionary(g => g.Key, g => g.Count());

            // en los rangos que ya preocupan se guardan los numeros de ticket para verlos al pasar el mouse
            Indicadores.TicketsPorRango = porRango
                .Where(g => RangosConTickets.Contains(g.Key))
                .ToDictionary(g => g.Key, g => "Ticket: " + string.Join(", ", g.Select(c => c.NumeroTicket)));

            Indicadores.TotalEscalados = tickets.Count(t => t.Escalado);
            Indicadores.PorcentajeEscalados = Porcentaje(Indicadores.TotalEscalados, Indicadores.TotalTickets);

            Indicadores.TicketsPorSistema = Agrupar(tickets, t => t.Sistema?.Trim().ToUpper(), "SIN ESPECIFICAR");
            Indicadores.ClientesFrecuentes = Agrupar(tickets, t => t.Cliente?.Trim().ToUpper(), "SIN CLIENTE")
                .Where(c => c.Value >= MinimoTicketsCliente)
                .Take(MaximoClientes)
                .ToDictionary(c => c.Key, c => c.Value);
            Indicadores.TicketsPorTipo = Agrupar(tickets, t => t.Tipo, "Sin tipo");

            // numeros de ticket de los tipos que mas importan, para verlos al pasar el mouse
            Indicadores.TicketsDeTipo = tickets
                .Where(t => TiposConTickets.Contains(t.Tipo))
                .GroupBy(t => t.Tipo)
                .ToDictionary(g => g.Key, g => "Ticket: " + string.Join(", ", g.Select(t => t.NumeroTicket)));
            Indicadores.EscaladosPorArea = Agrupar(tickets.Where(t => t.Escalado), t => t.AreaEscalada, "Sin área");

            var tareas = await _context.TareasProgramadas
                .AsNoTracking()
                .Include(t => t.TipoTarea)
                .Where(t => t.FechaSolicitud >= desde && t.FechaSolicitud < hasta)
                .ToListAsync();

            Indicadores.TotalTareas = tareas.Count;
            Indicadores.TareasResueltas = tareas.Count(t => t.Estatus == "Resuelta");
            Indicadores.PorcentajeAvancePrograma = Porcentaje(Indicadores.TareasResueltas, Indicadores.TotalTareas);

            // servicios internos: tareas de cualquier tipo menos Externo
            var internas = tareas
                .Where(t => !string.Equals(t.TipoTarea?.Nombre?.Trim(), TipoTareaExterno, StringComparison.OrdinalIgnoreCase))
                .ToList();

            Indicadores.ServiciosInternos = internas.Count;
            Indicadores.InternosPorTipo = internas
                .GroupBy(t => t.TipoTarea?.Nombre ?? "General")
                .OrderByDescending(g => g.Count())
                .ToDictionary(g => g.Key, g => g.Count());

            GraficasGuardadas = await _context.GraficasPersonalizadas.AsNoTracking()
                .OrderBy(g => g.Orden).ThenBy(g => g.IdGrafica).ToListAsync();
            GraficasExtra = await GraficasPersonalizadas.CalcularAsync(_context, GraficasGuardadas.Where(g => g.Activa), desde, hasta, FiltroOrigen, Sistemas);
        }

        // ---------- catalogo de graficas personalizadas ----------

        [Permiso(Accion.Editar)]
        public async Task<IActionResult> OnPostGuardarGraficaAsync([FromBody] GraficaPersonalizada datos)
        {
            var fuente = GraficasPersonalizadas.Fuente(datos.Fuente);
            datos.Titulo = (datos.Titulo ?? "").Trim();

            if (datos.Titulo.Length == 0) return Respuesta(false, "Escribe el título de la gráfica.");
            if (fuente == null) return Respuesta(false, "Elige de qué módulo salen los datos.");
            if (datos.AgruparPor != GraficasPersonalizadas.CampoMes && fuente.Campos.All(c => c.Clave != datos.AgruparPor))
                return Respuesta(false, "Elige por qué campo se agrupa.");
            if (!GraficasPersonalizadas.Tipos.Contains(datos.TipoGrafica)) return Respuesta(false, "Elige el tipo de gráfica.");

            // el filtro es opcional: sin campo o sin valor no se guarda
            bool conFiltro = !string.IsNullOrWhiteSpace(datos.FiltroCampo) && !string.IsNullOrWhiteSpace(datos.FiltroValor);
            if (conFiltro && fuente.Campos.All(c => c.Clave != datos.FiltroCampo)) return Respuesta(false, "El campo del filtro no es válido.");

            var grafica = datos.IdGrafica > 0 ? await _context.GraficasPersonalizadas.FindAsync(datos.IdGrafica) : null;
            if (datos.IdGrafica > 0 && grafica == null) return Respuesta(false, "La gráfica ya no existe.");

            if (grafica == null)
            {
                grafica = new GraficaPersonalizada
                {
                    Orden = (await _context.GraficasPersonalizadas.MaxAsync(g => (int?)g.Orden) ?? 0) + 1
                };
                _context.GraficasPersonalizadas.Add(grafica);
            }

            grafica.Titulo = datos.Titulo.Length > 100 ? datos.Titulo[..100] : datos.Titulo;
            grafica.Fuente = fuente.Clave;
            grafica.AgruparPor = datos.AgruparPor;
            grafica.TipoGrafica = datos.TipoGrafica;
            grafica.Maximo = Math.Clamp(datos.Maximo, 2, 20);
            grafica.FiltroCampo = conFiltro ? datos.FiltroCampo : null;
            grafica.FiltroOperador = conFiltro ? (GraficasPersonalizadas.Operadores.ContainsKey(datos.FiltroOperador ?? "") ? datos.FiltroOperador : "igual") : null;
            grafica.FiltroValor = conFiltro ? datos.FiltroValor!.Trim() : null;
            grafica.Activa = datos.Activa;

            await _context.SaveChangesAsync();
            return Respuesta(true);
        }

        [Permiso(Accion.Editar)]
        public async Task<IActionResult> OnPostActivarGraficaAsync(int idGrafica, bool activa)
        {
            var grafica = await _context.GraficasPersonalizadas.FindAsync(idGrafica);
            if (grafica == null) return Respuesta(false, "La gráfica ya no existe.");

            grafica.Activa = activa;
            await _context.SaveChangesAsync();
            return Respuesta(true);
        }

        [Permiso(Accion.Editar)]
        public async Task<IActionResult> OnPostEliminarGraficaAsync(int idGrafica)
        {
            var grafica = await _context.GraficasPersonalizadas.FindAsync(idGrafica);
            if (grafica == null) return Respuesta(false, "La gráfica ya no existe.");

            _context.GraficasPersonalizadas.Remove(grafica);
            await _context.SaveChangesAsync();
            return Respuesta(true);
        }

        // sube o baja una grafica en el orden en que aparecen
        [Permiso(Accion.Editar)]
        public async Task<IActionResult> OnPostMoverGraficaAsync(int idGrafica, int direccion)
        {
            var lista = await _context.GraficasPersonalizadas.OrderBy(g => g.Orden).ThenBy(g => g.IdGrafica).ToListAsync();
            int i = lista.FindIndex(g => g.IdGrafica == idGrafica);
            int j = i + Math.Sign(direccion);
            if (i < 0 || j < 0 || j >= lista.Count) return Respuesta(true);

            (lista[i], lista[j]) = (lista[j], lista[i]);
            for (int k = 0; k < lista.Count; k++) lista[k].Orden = k + 1;

            await _context.SaveChangesAsync();
            return Respuesta(true);
        }

        private static JsonResult Respuesta(bool exito, string? mensaje = null) => new(new { exito, mensaje });

        private static double Porcentaje(int parte, int total)
        {
            return total > 0 ? Math.Round((double)parte / total * 100, 1) : 0;
        }

        // "01 al 07 oct" o "29 sep al 05 oct" si cambia de mes
        private static string RangoDias(DateTime inicio, DateTime fin)
        {
            string mesFin = NombresMeses[fin.Month - 1].ToLower();
            if (inicio.Month == fin.Month) return $"{inicio:dd} al {fin:dd} {mesFin}";

            return $"{inicio:dd} {NombresMeses[inicio.Month - 1].ToLower()} al {fin:dd} {mesFin}";
        }

        // cuenta los tickets por el campo indicado, de mayor a menor
        private static Dictionary<string, int> Agrupar(IEnumerable<Ticket> tickets, Func<Ticket, string?> campo, string sinValor)
        {
            return tickets
                .GroupBy(t => string.IsNullOrWhiteSpace(campo(t)) ? sinValor : campo(t)!)
                .OrderByDescending(g => g.Count())
                .ToDictionary(g => g.Key, g => g.Count());
        }
    }

    public class IndicadoresViewModel
    {
        public int TotalTickets { get; set; }
        public int TotalCerrados { get; set; }
        public int TotalEnCurso { get; set; }
        public int CerradosEnTiempo { get; set; }
        public int CerradosRetrasados { get; set; }
        public double PorcentajeEficiencia { get; set; }

        public int TotalLlamadas { get; set; }
        public int TotalCorreos { get; set; }
        public int TotalInternos { get; set; }
        public List<string> FechasEntrada { get; set; } = new();
        public string AgrupacionEntrada { get; set; } = "";
        public List<int> LlamadasPorFecha { get; set; } = new();
        public List<int> CorreosPorFecha { get; set; } = new();
        public List<string> MesesComparativa { get; set; } = new();
        public List<int> RecibidosPorMes { get; set; } = new();
        public List<int> CerradosPorMes { get; set; } = new();
        public string TituloComparativa { get; set; } = "";

        public double PromedioResolucionDias { get; set; }
        public double PromedioTotalDias { get; set; }
        public int CerradosEnPromedio { get; set; }
        public Dictionary<string, int> ResolucionPorRango { get; set; } = new();
        public Dictionary<string, string> TicketsPorRango { get; set; } = new();
        public Dictionary<string, string> TicketsDeTipo { get; set; } = new();

        public int TotalEscalados { get; set; }
        public double PorcentajeEscalados { get; set; }

        public int TotalTareas { get; set; }
        public int TareasResueltas { get; set; }
        public double PorcentajeAvancePrograma { get; set; }

        public int ServiciosInternos { get; set; }
        public Dictionary<string, int> InternosPorTipo { get; set; } = new();

        public Dictionary<string, int> TicketsPorSistema { get; set; } = new();
        public Dictionary<string, int> TicketsPorTipo { get; set; } = new();
        public Dictionary<string, int> EscaladosPorArea { get; set; } = new();
        public Dictionary<string, int> ClientesFrecuentes { get; set; } = new();

        // porcentaje de cada parte de la barra de eficiencia
        public double ParteDe(int cantidad) => TotalTickets > 0 ? Math.Round((double)cantidad / TotalTickets * 100, 2) : 0;
    }
}
