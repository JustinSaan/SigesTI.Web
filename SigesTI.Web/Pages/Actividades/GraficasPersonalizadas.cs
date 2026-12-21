using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SigesTI.Web.Data;
using SigesTI.Web.Models;
using SigesTI.Web.Pages.Shared;

namespace SigesTI.Web.Pages.Actividades
{
    // un campo por el que se puede agrupar o filtrar
    public record CampoFuente(string Clave, string Nombre);

    // un renglon de cualquier modulo: su fecha y el valor de cada campo (algunos traen varios, como los sistemas)
    public record RegistroFuente(DateTime? Fecha, Dictionary<string, string[]> Campos);

    // de donde salen los datos de una grafica personalizada
    public record FuenteGrafica(string Clave, string Nombre, string Unidad, List<CampoFuente> Campos,
        Func<ApplicationDbContext, DateTime, DateTime, string?, Task<List<RegistroFuente>>> Cargar);

    // grafica ya calculada, se dibuja igual en pantalla y en el PDF
    public record GraficaCalculada(GraficaPersonalizada Grafica, List<ParteGrafica> Partes, int Total, string Unidad)
    {
        public string Svg(float ancho, float alto) => Grafica.TipoGrafica switch
        {
            "Dona" => GraficasSvg.Dona(ancho, alto, Partes),
            "Ranking" => GraficasSvg.Paletas(ancho, alto, Partes, Total),
            "Columnas" => GraficasSvg.Columnas(ancho, alto, Partes.Select(p => p.Nombre).ToList(),
                new List<SerieGrafica> { new(Unidad, Partes.FirstOrDefault()?.Color ?? "#0284C7", "#FFFFFF", Partes.Select(p => p.Valor).ToList()) },
                GraficasPersonalizadas.NombreCampo(Grafica.Fuente, Grafica.AgruparPor)),
            _ => GraficasSvg.Barras(ancho, alto, Partes)
        };
    }

    /*
     * Gráficas personalizadas de Indicadores: salen de cualquier módulo menos Cuenta.
     * Para agregar un módulo o un campo basta con sumarlo a la lista Fuentes.
     * Todas respetan el período elegido; "Mes" agrupa por mes de la fecha de cada registro.
     */
    public static class GraficasPersonalizadas
    {
        public const string CampoMes = "Mes";

        public static readonly string[] Tipos = { "Barras", "Dona", "Ranking", "Columnas" };
        public static readonly Dictionary<string, string> Operadores = new()
        {
            ["igual"] = "es igual a", ["contiene"] = "contiene", ["distinto"] = "es distinto de"
        };

        private static readonly string[] Paleta = { "#0284C7", "#7C3AED", "#059669", "#EA580C", "#DB2777", "#0891B2", "#D97706", "#4F46E5", "#DC2626", "#65A30D" };
        private const string ColorOtros = "#94A3B8";
        private static readonly string[] Meses = { "Ene", "Feb", "Mar", "Abr", "May", "Jun", "Jul", "Ago", "Sep", "Oct", "Nov", "Dic" };

        public static readonly List<FuenteGrafica> Fuentes = new()
        {
            new("tickets", "Reporte de tickets", "Tickets", Campos(
                    ("Sistema", "Sistema"), ("Cliente", "Cliente"), ("Tipo", "Tipo de requerimiento"), ("Origen", "Medio de entrada"),
                    ("Estatus", "Estatus"), ("Ejecutivo", "Ejecutivo"), ("Reporto", "Quién reportó"),
                    ("Escalado", "Escalado (Sí/No)"), ("AreaEscalada", "Área escalada")),
                async (db, desde, hasta, origen) =>
                {
                    var query = db.Tickets.AsNoTracking().Where(t => t.Activo && t.FechaEntrada >= desde && t.FechaEntrada < hasta);
                    if (!string.IsNullOrWhiteSpace(origen)) query = query.Where(t => t.Origen == origen);

                    return (await query.ToListAsync()).Select(t => Registro(t.FechaEntrada,
                        ("Sistema", t.Sistema), ("Cliente", t.Cliente), ("Tipo", t.Tipo), ("Origen", t.Origen),
                        ("Estatus", t.Estatus), ("Ejecutivo", t.Ejecutivo), ("Reporto", t.Reporto),
                        ("Escalado", t.Escalado ? "Sí" : "No"), ("AreaEscalada", t.Escalado ? t.AreaEscalada : null))).ToList();
                }),

            new("tareas", "Tareas generales", "Tareas", Campos(
                    ("Tipo", "Tipo de tarea"), ("Asignado", "Persona asignada"), ("Solicitante", "Solicitante"), ("Estatus", "Estatus")),
                async (db, desde, hasta, _) =>
                {
                    var tareas = await db.TareasProgramadas.AsNoTracking().Include(t => t.TipoTarea).Include(t => t.PersonaAsignada)
                        .Where(t => t.FechaSolicitud >= desde && t.FechaSolicitud < hasta).ToListAsync();

                    return tareas.Select(t => Registro(t.FechaSolicitud,
                        ("Tipo", t.TipoTarea?.Nombre), ("Asignado", t.PersonaAsignada?.Nombre),
                        ("Solicitante", t.PersonaSolicitante), ("Estatus", t.Estatus))).ToList();
                }),

            new("respaldos", "Plan de respaldos", "Respaldos", Campos(
                    ("Equipo", "Equipo"), ("Area", "Área"), ("Ejecutivo", "Ejecutivo"), ("Estado", "Estado")),
                async (db, desde, hasta, _) =>
                {
                    var respaldos = await db.ProgramacionRespaldos.AsNoTracking().Include(p => p.EquipoRespaldo).ThenInclude(e => e!.Personal)
                        .Where(p => p.FechaProgramada >= desde && p.FechaProgramada < hasta).ToListAsync();

                    return respaldos.Select(p => Registro(p.FechaProgramada,
                        ("Equipo", p.EquipoRespaldo?.Hostname), ("Area", p.AreaHistorica ?? p.EquipoRespaldo?.Area),
                        ("Ejecutivo", p.EjecutivoHistorico ?? p.EquipoRespaldo?.Personal?.Nombre ?? p.EquipoRespaldo?.EjecutivoManual), ("Estado", p.Estado))).ToList();
                }),

            new("campana", "Campaña de renovación", "Clientes", Campos(
                    ("TipoCliente", "Tipo de cliente"), ("Empresa", "Empresa"), ("Sistemas", "Sistemas"),
                    ("Ejecutivo", "Ejecutivo asignado"), ("Estatus", "Estatus")),
                async (db, desde, hasta, _) =>
                {
                    // la campaña es por mes: entra si su mes cae en el período (año * 100 + mes)
                    int primero = desde.Year * 100 + desde.Month;
                    int ultimo = hasta.AddDays(-1).Year * 100 + hasta.AddDays(-1).Month;
                    var detalles = await db.CampanaRenovacionDetalle.AsNoTracking().Include(d => d.Campana)
                        .Where(d => d.Campana!.Anio * 100 + d.Campana.Mes >= primero && d.Campana.Anio * 100 + d.Campana.Mes <= ultimo)
                        .ToListAsync();

                    return detalles.Select(d => Registro(new DateTime(d.Campana!.Anio, d.Campana.Mes, 1),
                            ("TipoCliente", d.TipoCliente), ("Empresa", d.Empresa), ("Ejecutivo", d.EjecutivoAsignado), ("Estatus", d.Estatus))
                        .ConVarios("Sistemas", d.Sistemas)).ToList();
                }),

            new("solicitudes", "Requerimientos (solicitudes)", "Solicitudes", Campos(
                    ("Estatus", "Estatus"), ("Solicitante", "Solicitante"), ("Area", "Área del solicitante"), ("Puesto", "Puesto"),
                    ("Ejecutivo", "Ejecutivo asignado"), ("Sistemas", "Sistemas solicitados"), ("AutorizadoPor", "Autorizado por")),
                async (db, desde, hasta, _) =>
                {
                    var solicitudes = await db.Solicitudes.AsNoTracking().Include(s => s.Personal)
                        .Where(s => s.FechaIngreso >= desde && s.FechaIngreso < hasta).ToListAsync();

                    return solicitudes.Select(s => Registro(s.FechaIngreso,
                            ("Estatus", s.Estatus), ("Solicitante", s.Personal?.Nombre), ("Area", s.Personal?.Area),
                            ("Puesto", s.PuestoSolicitante ?? s.Personal?.Puesto), ("Ejecutivo", s.EjecutivoAsignado), ("AutorizadoPor", s.AutorizadoPor))
                        .ConVarios("Sistemas", s.SistemasDetalle)).ToList();
                })
        };

        public static FuenteGrafica? Fuente(string? clave) => Fuentes.FirstOrDefault(f => f.Clave == clave);

        public static string NombreCampo(string fuente, string campo) =>
            campo == CampoMes ? "Mes" : Fuente(fuente)?.Campos.FirstOrDefault(c => c.Clave == campo)?.Nombre ?? campo;

        // calcula todas las graficas; las fuentes se cargan una sola vez aunque varias graficas las usen
        public static async Task<List<GraficaCalculada>> CalcularAsync(ApplicationDbContext db, IEnumerable<GraficaPersonalizada> graficas,
            DateTime desde, DateTime hasta, string? origen, IList<SistemaTicket> sistemas)
        {
            var cargadas = new Dictionary<string, List<RegistroFuente>>();
            var resultado = new List<GraficaCalculada>();

            foreach (var grafica in graficas)
            {
                var fuente = Fuente(grafica.Fuente);
                if (fuente == null) continue;

                if (!cargadas.TryGetValue(fuente.Clave, out var registros))
                {
                    registros = await fuente.Cargar(db, desde, hasta, origen);
                    cargadas[fuente.Clave] = registros;
                }

                var filtrados = registros.Where(r => CumpleFiltro(r, grafica)).ToList();
                resultado.Add(new GraficaCalculada(grafica, Partes(filtrados, grafica, sistemas), filtrados.Count, fuente.Unidad));
            }

            return resultado;
        }

        private static List<ParteGrafica> Partes(List<RegistroFuente> registros, GraficaPersonalizada grafica, IList<SistemaTicket> sistemas)
        {
            // por mes van en orden de fecha y sin recortar
            if (grafica.AgruparPor == CampoMes)
            {
                return registros
                    .Where(r => r.Fecha.HasValue)
                    .GroupBy(r => new DateTime(r.Fecha!.Value.Year, r.Fecha.Value.Month, 1))
                    .OrderBy(g => g.Key)
                    .Select((g, i) => new ParteGrafica($"{Meses[g.Key.Month - 1]} {g.Key:yy}", g.Count(), Paleta[i % Paleta.Length]))
                    .ToList();
            }

            var grupos = registros
                .SelectMany(r => Valores(r, grafica.AgruparPor).DefaultIfEmpty("Sin especificar"))
                .GroupBy(v => v.Trim().ToUpper())
                .Select(g => (Nombre: g.First().Trim(), Valor: g.Count()))
                .OrderByDescending(g => g.Valor)
                .ToList();

            int maximo = Math.Clamp(grafica.Maximo, 2, 20);
            var partes = grupos.Take(maximo)
                .Select((g, i) =>
                {
                    // si el valor es un sistema del catalogo se usa su color
                    var sistema = SistemaTicket.Buscar(sistemas, g.Nombre);
                    return new ParteGrafica(g.Nombre, g.Valor, sistema?.ColorFondo ?? Paleta[i % Paleta.Length], sistema?.ColorTexto);
                })
                .ToList();

            int resto = grupos.Skip(maximo).Sum(g => g.Valor);
            if (resto > 0) partes.Add(new ParteGrafica("Otros", resto, ColorOtros));

            return partes;
        }

        // sin acentos ni mayusculas: "zoe" encuentra "ZOÉ"
        private static bool CumpleFiltro(RegistroFuente registro, GraficaPersonalizada grafica)
        {
            if (string.IsNullOrWhiteSpace(grafica.FiltroCampo) || string.IsNullOrWhiteSpace(grafica.FiltroValor)) return true;

            var comparador = CultureInfo.InvariantCulture.CompareInfo;
            const CompareOptions opciones = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
            string buscado = grafica.FiltroValor.Trim();
            var valores = Valores(registro, grafica.FiltroCampo);

            bool Igual(string v) => comparador.Compare(v.Trim(), buscado, opciones) == 0;

            return grafica.FiltroOperador switch
            {
                "contiene" => valores.Any(v => comparador.IndexOf(v, buscado, opciones) >= 0),
                "distinto" => !valores.Any(Igual),
                _ => valores.Any(Igual)
            };
        }

        private static IEnumerable<string> Valores(RegistroFuente registro, string campo)
        {
            if (campo == CampoMes && registro.Fecha.HasValue)
                return new[] { $"{Meses[registro.Fecha.Value.Month - 1]} {registro.Fecha.Value:yy}" };

            return registro.Campos.TryGetValue(campo, out var valores) ? valores : Array.Empty<string>();
        }

        private static List<CampoFuente> Campos(params (string Clave, string Nombre)[] campos) =>
            campos.Select(c => new CampoFuente(c.Clave, c.Nombre)).ToList();

        private static RegistroFuente Registro(DateTime? fecha, params (string Campo, string? Valor)[] campos) =>
            new(fecha, campos.ToDictionary(c => c.Campo, c => string.IsNullOrWhiteSpace(c.Valor) ? Array.Empty<string>() : new[] { c.Valor.Trim() }));

        // campos con varios valores en un texto ("SITA, VUCEM" o uno por renglon)
        private static RegistroFuente ConVarios(this RegistroFuente registro, string campo, string? texto)
        {
            registro.Campos[campo] = (texto ?? "")
                .Split(new[] { ',', '\n', '\r', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
            return registro;
        }
    }
}
