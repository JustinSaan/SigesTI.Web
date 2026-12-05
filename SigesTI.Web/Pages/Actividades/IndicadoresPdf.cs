using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SigesTI.Web.Pages.Shared;

namespace SigesTI.Web.Pages.Actividades
{
    // las graficas se dibujan en svg (GraficasSvg.cs) para que queden vectoriales y se vean nitidas
    public static class IndicadoresPdf
    {
        private const string Texto = "#0F172A";
        private const string TextoSuave = "#475569";
        private const string TextoTenue = "#94A3B8";
        private const string Linea = "#E2E8F0";

        private const string BordeRecuadro = "#BFDBFE";
        private const string FondoTitulo = "#EFF6FF";
        private const string ColorTitulo = "#1E40AF";

        private const string Azul = "#0284C7";
        private const string Verde = "#15803D";
        private const string Morado = "#6D28D9";
        private const string Ambar = "#B45309";
        private const string Cian = "#0E7490";

        // mismos colores que Reporte de Tickets
        private const string ColorEnTiempo = "#10B981";
        private const string ColorRetrasado = "#6366F1";
        private const string ColorEnCurso = "#F59E0B";

        // hoja 1: tarjetas y dos graficas grandes, hoja 2: cuatro graficas
        private const float AltoGraficaHoja1 = 270;
        private const float AltoGraficaHoja2 = 190;

        private static readonly CultureInfo Invariante = CultureInfo.InvariantCulture;

        // iconos de las tarjetas, los mismos de bootstrap-icons que en pantalla (el PDF no puede usar la fuente web)
        private const string IconoTickets = "M8 1.013Q6.667 1.013 5.493 1.68Q4.32 2.347 3.653 3.493Q2.987 4.64 2.987 5.973L2.987 6.987L4 6.987Q4.427 6.987 4.72 7.28Q5.013 7.573 5.013 8L5.013 10.987Q5.013 11.413 4.72 11.707Q4.427 12 4 12L2.987 12Q2.56 12 2.293 11.707Q2.027 11.413 2.027 10.987L2.027 5.973Q2.027 4.373 2.827 2.987Q3.627 1.6 4.987 0.8Q6.347 0 8 0Q9.653 0 11.013 0.8Q12.373 1.6 13.2 2.987Q14.027 4.373 14.027 5.973L14.027 12Q14.027 13.013 13.28 13.76Q12.533 14.507 11.52 14.507L9.387 14.507Q9.227 14.72 8.987 14.853Q8.747 14.987 8.48 14.987L7.52 14.987Q7.093 14.987 6.8 14.693Q6.507 14.4 6.507 14Q6.507 13.6 6.8 13.307Q7.093 13.013 7.52 13.013L8.48 13.013Q8.747 13.013 8.987 13.147Q9.227 13.28 9.387 13.493L11.52 13.493Q12.107 13.493 12.56 13.067Q13.013 12.64 13.013 12L12 12Q11.573 12 11.28 11.707Q10.987 11.413 10.987 10.987L10.987 8Q10.987 7.573 11.28 7.28Q11.573 6.987 12 6.987L13.013 6.987L13.013 5.973Q13.013 4.64 12.347 3.493Q11.68 2.347 10.507 1.68Q9.333 1.013 8 1.013L8 1.013Z";
        private const string IconoEficiencia = "M2.507 8Q2.507 6.507 3.227 5.227Q3.947 3.947 5.227 3.227Q6.507 2.507 8 2.507Q9.493 2.507 10.773 3.253Q10.933 3.36 11.12 3.307Q11.307 3.253 11.413 3.067Q11.52 2.88 11.467 2.667Q11.413 2.453 11.253 2.347Q9.973 1.653 8.56 1.52Q7.147 1.387 5.787 1.893Q4.427 2.4 3.413 3.413Q2.4 4.427 1.893 5.787Q1.387 7.147 1.52 8.56Q1.653 9.973 2.373 11.253Q3.093 12.533 4.267 13.333Q5.44 14.133 6.853 14.4Q8.267 14.667 9.68 14.293Q11.093 13.92 12.187 12.987Q13.28 12.053 13.893 10.747Q14.507 9.44 14.507 8Q14.507 7.787 14.347 7.653Q14.187 7.52 14 7.52Q13.813 7.52 13.653 7.653Q13.493 7.787 13.493 8Q13.493 9.493 12.747 10.747Q12 12 10.747 12.747Q9.493 13.493 8 13.493Q6.507 13.493 5.253 12.747Q4 12 3.253 10.747Q2.507 9.493 2.507 8L2.507 8ZM15.36 3.36Q15.52 3.2 15.52 2.987Q15.52 2.773 15.36 2.64Q15.2 2.507 14.987 2.507Q14.773 2.507 14.667 2.667L8 9.28L5.333 6.667Q5.227 6.507 5.013 6.507Q4.8 6.507 4.64 6.64Q4.48 6.773 4.48 6.987Q4.48 7.2 4.64 7.36L7.627 10.347Q7.787 10.507 8 10.507Q8.213 10.507 8.373 10.347L15.36 3.36L15.36 3.36Z";
        private const string IconoEscalados = "M6.027 3.52Q6.027 2.88 6.453 2.427Q6.88 1.973 7.52 2.027L8.48 2.027Q9.12 1.973 9.573 2.427Q10.027 2.88 9.973 3.52L9.973 4.48Q9.973 5.12 9.547 5.547Q9.12 5.973 8.48 5.973L8.48 6.987L14.027 6.987Q14.187 6.987 14.347 7.147Q14.507 7.307 14.507 7.52L14.507 8.48Q14.507 8.693 14.347 8.853Q14.187 9.013 14 9.013Q13.813 9.013 13.653 8.853Q13.493 8.693 13.493 8.48L13.493 8L8.48 8L8.48 8.48Q8.48 8.693 8.347 8.853Q8.213 9.013 8 9.013Q7.787 9.013 7.653 8.853Q7.52 8.693 7.52 8.48L7.52 8L2.507 8L2.507 8.48Q2.507 8.693 2.347 8.853Q2.187 9.013 2 9.013Q1.813 9.013 1.653 8.853Q1.493 8.693 1.493 8.48L1.493 7.52Q1.493 7.307 1.653 7.147Q1.813 6.987 2.027 6.987L7.52 6.987L7.52 5.973Q6.88 6.027 6.453 5.573Q6.027 5.12 6.027 4.48L6.027 3.52L6.027 3.52ZM8.48 5.013Q8.693 5.013 8.853 4.853Q9.013 4.693 9.013 4.48L9.013 3.52Q9.013 3.307 8.853 3.147Q8.693 2.987 8.48 2.987L7.52 2.987Q7.307 2.987 7.147 3.147Q6.987 3.307 6.987 3.52L6.987 4.48Q6.987 4.693 7.147 4.853Q7.307 5.013 7.52 5.013L8.48 5.013L8.48 5.013ZM0 11.52Q0 10.88 0.427 10.453Q0.853 10.027 1.493 10.027L2.507 10.027Q3.147 9.973 3.573 10.427Q4 10.88 4 11.52L4 12.48Q4 13.12 3.573 13.547Q3.147 13.973 2.507 13.973L1.493 13.973Q0.853 13.973 0.427 13.547Q0 13.12 0 12.48L0 11.52L0 11.52ZM1.493 10.987Q1.28 10.987 1.147 11.147Q1.013 11.307 1.013 11.52L1.013 12.48Q1.013 12.693 1.147 12.853Q1.28 13.013 1.493 13.013L2.507 13.013Q2.72 13.013 2.853 12.853Q2.987 12.693 2.987 12.48L2.987 11.52Q2.987 11.307 2.853 11.147Q2.72 10.987 2.507 10.987L1.493 10.987L1.493 10.987ZM6.027 11.52Q6.027 10.88 6.453 10.453Q6.88 10.027 7.52 10.027L8.48 10.027Q9.12 9.973 9.573 10.427Q10.027 10.88 9.973 11.52L9.973 12.48Q9.973 13.12 9.547 13.547Q9.12 13.973 8.48 13.973L7.52 13.973Q6.88 14.027 6.453 13.573Q6.027 13.12 6.027 12.48L6.027 11.52L6.027 11.52ZM7.52 10.987Q7.307 10.987 7.147 11.147Q6.987 11.307 6.987 11.52L6.987 12.48Q6.987 12.693 7.147 12.853Q7.307 13.013 7.52 13.013L8.48 13.013Q8.693 13.013 8.853 12.853Q9.013 12.693 9.013 12.48L9.013 11.52Q9.013 11.307 8.853 11.147Q8.693 10.987 8.48 10.987L7.52 10.987L7.52 10.987ZM12 11.52Q12 10.88 12.427 10.427Q12.853 9.973 13.493 10.027L14.507 10.027Q15.147 9.973 15.573 10.427Q16 10.88 16 11.52L16 12.48Q16 13.12 15.573 13.547Q15.147 13.973 14.507 13.973L13.493 13.973Q12.853 14.027 12.427 13.573Q12 13.12 12 12.48L12 11.52L12 11.52ZM13.493 10.987Q13.28 10.987 13.147 11.147Q13.013 11.307 13.013 11.52L13.013 12.48Q13.013 12.693 13.147 12.853Q13.28 13.013 13.493 13.013L14.507 13.013Q14.72 13.013 14.853 12.853Q14.987 12.693 14.987 12.48L14.987 11.52Q14.987 11.307 14.853 11.147Q14.72 10.987 14.507 10.987L13.493 10.987L13.493 10.987Z";
        private const string IconoTareas = "M10.88 8.16Q10.987 8.267 10.987 8.48Q10.987 8.693 10.88 8.853L7.84 11.84Q7.733 12 7.52 12Q7.307 12 7.147 11.84L5.653 10.347Q5.493 10.187 5.493 10Q5.493 9.813 5.653 9.653Q5.813 9.493 6 9.493Q6.187 9.493 6.347 9.653L7.52 10.773L10.133 8.16Q10.293 8 10.507 8Q10.72 8 10.88 8.16L10.88 8.16ZM3.52 0Q3.733 0 3.867 0.133Q4 0.267 4 0.48L4 1.013L12 1.013L12 0.48Q12 0.267 12.133 0.133Q12.267 0 12.48 0Q12.693 0 12.853 0.133Q13.013 0.267 13.013 0.48L13.013 1.013L14.027 1.013Q14.827 1.013 15.413 1.6Q16 2.187 16 2.987L16 13.973Q16 14.827 15.413 15.413Q14.827 16 13.973 16L2.027 16Q1.173 16 0.587 15.413Q0 14.827 0 14.027L0 2.987Q0 2.187 0.587 1.6Q1.173 1.013 2.027 1.013L2.987 1.013L2.987 0.48Q2.987 0.267 3.147 0.133Q3.307 0 3.52 0L3.52 0ZM2.027 1.973Q1.6 1.973 1.307 2.267Q1.013 2.56 1.013 2.987L1.013 13.973Q1.013 14.4 1.307 14.693Q1.6 14.987 2.027 14.987L14.027 14.987Q14.4 14.987 14.693 14.693Q14.987 14.4 14.987 13.973L14.987 2.987Q14.987 2.56 14.693 2.267Q14.4 1.973 14.027 1.973L2.027 1.973L2.027 1.973ZM2.507 4Q2.507 3.787 2.64 3.653Q2.773 3.52 2.987 3.52L13.013 3.52Q13.227 3.52 13.36 3.653Q13.493 3.787 13.493 4L13.493 5.013Q13.493 5.227 13.36 5.36Q13.227 5.493 13.013 5.493L2.987 5.493Q2.773 5.493 2.64 5.36Q2.507 5.227 2.507 5.013L2.507 4L2.507 4Z";
        private const string IconoTiempo = "M8.48 5.6Q8.48 5.387 8.347 5.253Q8.213 5.12 8 5.12Q7.787 5.12 7.653 5.253Q7.52 5.387 7.52 5.6L7.52 8.48L4.48 8.48Q4.267 8.48 4.133 8.64Q4 8.8 4 9.013Q4 9.227 4.133 9.36Q4.267 9.493 4.48 9.493L8 9.493Q8.213 9.493 8.347 9.36Q8.48 9.227 8.48 9.013L8.48 5.6L8.48 5.6ZM6.507 1.013Q6.507 0.8 6.64 0.64Q6.773 0.48 6.987 0.48L9.013 0.48Q9.227 0.48 9.36 0.64Q9.493 0.8 9.493 1.013Q9.493 1.227 9.36 1.36Q9.227 1.493 9.013 1.493L9.013 2.08Q11.04 2.347 12.587 3.733L12.96 3.36L12.587 2.987Q12.427 2.827 12.427 2.64Q12.427 2.453 12.587 2.293Q12.747 2.133 12.96 2.133Q13.173 2.133 13.28 2.293L14.72 3.68Q14.933 3.893 14.853 4.187Q14.773 4.48 14.48 4.56Q14.187 4.64 14.027 4.427L13.653 4.053L13.28 4.427Q14.347 5.6 14.747 7.12Q15.147 8.64 14.907 10.16Q14.667 11.68 13.76 12.987Q12.853 14.293 11.493 15.067Q10.133 15.84 8.587 15.973Q7.04 16.107 5.547 15.547Q4.053 14.987 2.987 13.867Q1.92 12.747 1.387 11.28Q0.853 9.813 1.04 8.24Q1.227 6.667 2.027 5.333Q2.827 4 4.133 3.147Q5.44 2.293 6.987 2.08L6.987 1.493Q6.773 1.493 6.64 1.36Q6.507 1.227 6.507 1.013L6.507 1.013ZM8 2.987Q6.347 2.987 4.987 3.813Q3.627 4.64 2.827 6Q2.027 7.36 2.027 8.987Q2.027 10.613 2.827 12Q3.627 13.387 4.987 14.187Q6.347 14.987 8 14.987Q9.653 14.987 11.013 14.187Q12.373 13.387 13.2 12Q14.027 10.613 14.027 8.987Q14.027 7.36 13.2 6Q12.373 4.64 11.013 3.813Q9.653 2.987 8 2.987L8 2.987Z";

        public static byte[] Generar(IndicadoresModel modelo, DateTime fechaGeneracion)
        {
            var ind = modelo.Indicadores;

            return Document.Create(documento =>
            {
                documento.Page(pagina =>
                {
                    pagina.Size(PageSizes.Letter.Landscape());
                    pagina.MarginTop(12, Unit.Millimetre);
                    pagina.MarginHorizontal(12, Unit.Millimetre);
                    pagina.MarginBottom(10, Unit.Millimetre);

                    pagina.DefaultTextStyle(estilo => estilo.FontFamily("Segoe UI").FontSize(9).FontColor(Texto));

                    pagina.Content().Column(columna =>
                    {
                        columna.Item().Element(c => EncabezadoPdf.Encabezado(c, "Indicadores y Métricas del Área de Soporte Técnico", fechaGeneracion));

                        columna.Item().PaddingTop(12).AlignCenter().Text(texto =>
                        {
                            texto.Span("Período de evaluación: ").Bold();
                            texto.Span(modelo.Periodo).FontColor(TextoSuave);

                            if (!string.IsNullOrWhiteSpace(modelo.FiltroOrigen))
                            {
                                texto.Span("   ·   Origen: ").Bold();
                                texto.Span(modelo.FiltroOrigen).FontColor(TextoSuave);
                            }
                        });

                        // hoja 1
                        columna.Item().PaddingTop(10).Element(c => Tarjetas(c, modelo));

                        columna.Item().PaddingTop(12).Row(fila =>
                        {
                            fila.Spacing(12);
                            fila.RelativeItem().Element(c => Panel(c, "Tickets por sistema", ind.TotalTickets, AltoGraficaHoja1,
                                g => Grafica(g, ind.TotalTickets, (an, al) => GraficasSvg.Dona(an, al, modelo.PartesSistemas), "Sin tickets en el período")));
                            fila.RelativeItem().Element(c => Panel(c, "Tipo de requerimiento", ind.TicketsPorTipo.Count, AltoGraficaHoja1,
                                g => Grafica(g, ind.TotalTickets, (an, al) => GraficasSvg.Barras(an, al, modelo.PartesTipos), "Sin tickets en el período")));
                        });

                        // hoja 2: las otras cuatro graficas y las observaciones
                        columna.Item().PageBreak();

                        columna.Item().Row(fila =>
                        {
                            fila.Spacing(12);
                            fila.RelativeItem().Element(c => Panel(c, "Medio de entrada", ind.TotalLlamadas + ind.TotalCorreos, AltoGraficaHoja2,
                                g => Grafica(g, ind.TotalLlamadas + ind.TotalCorreos, (an, al) => GraficasSvg.Columnas(an, al, ind.FechasEntrada, modelo.SeriesOrigen, ind.AgrupacionEntrada), "Sin llamadas ni correos en el período")));
                            fila.RelativeItem().Element(c => Panel(c, "Escalados por área destino", ind.TotalEscalados, AltoGraficaHoja2,
                                g => Grafica(g, ind.TotalEscalados, (an, al) => GraficasSvg.Radar(an, al, modelo.PartesEscalados, IndicadoresModel.ColorEscalados), "No hubo tickets escalados")));
                        });

                        int servicios = ind.ServiciosInternos + ind.TotalTickets;
                        columna.Item().PaddingTop(12).Row(fila =>
                        {
                            fila.Spacing(12);
                            fila.RelativeItem().Element(c => Panel(c, "Clientes más frecuentes", ind.ClientesFrecuentes.Count, AltoGraficaHoja2,
                                g => Grafica(g, ind.ClientesFrecuentes.Count, (an, al) => GraficasSvg.Paletas(an, al, modelo.PartesClientes, ind.TotalTickets), modelo.AvisoClientes)));
                            fila.RelativeItem().Element(c => Panel(c, "Servicios internos y externos", servicios, AltoGraficaHoja2,
                                g => Grafica(g, servicios, (an, al) => GraficasSvg.Comparativo(an, al, modelo.ParteInternos, modelo.DetalleInternos, modelo.ParteExternos, modelo.DetalleExternos), "Sin servicios en el período")));
                        });

                        // hoja 3: comparativa mensual y tiempo de resolucion
                        columna.Item().PageBreak();

                        columna.Item().Row(fila =>
                        {
                            fila.Spacing(12);
                            fila.RelativeItem().Element(c => Panel(c, "Comparativa mensual", ind.TotalTickets, AltoGraficaHoja1,
                                g => Grafica(g, ind.TotalTickets, (an, al) => GraficasSvg.Columnas(an, al, ind.MesesComparativa, modelo.SeriesMensuales, ind.TituloComparativa), "Sin tickets en el período")));
                            fila.RelativeItem().Element(c => Panel(c, "Tiempo promedio de resolución", ind.TotalCerrados, AltoGraficaHoja1,
                                g => Grafica(g, ind.TotalCerrados, (an, al) => GraficasSvg.Promedio(an, al, modelo.PromedioResolucion, "días promedio", modelo.DetalleResolucion, modelo.PartesResolucion, ColorEnTiempo), "Sin tickets cerrados en el período")));
                        });

                        // graficas personalizadas activas: cuatro por hoja, de dos en dos
                        for (int i = 0; i < modelo.GraficasExtra.Count; i += 2)
                        {
                            var par = modelo.GraficasExtra.Skip(i).Take(2).ToList();
                            if (i % 4 == 0) columna.Item().PageBreak();

                            columna.Item().PaddingTop(i % 4 == 0 ? 0 : 12).Row(fila =>
                            {
                                fila.Spacing(12);
                                foreach (var extra in par)
                                {
                                    fila.RelativeItem().Element(c => Panel(c, extra.Grafica.Titulo, extra.Total, AltoGraficaHoja2,
                                        g => Grafica(g, extra.Total, extra.Svg, "Sin registros en el período")));
                                }
                                if (par.Count == 1) fila.RelativeItem();
                            });
                        }

                        if (!string.IsNullOrWhiteSpace(modelo.Observaciones))
                        {
                            columna.Item().PaddingTop(12).Element(c => Observaciones(c, modelo.Observaciones));
                        }
                    });

                    pagina.Footer().Element(EncabezadoPdf.Pie);
                });
            }).GeneratePdf();
        }

        private static void Tarjetas(IContainer contenedor, IndicadoresModel modelo)
        {
            var ind = modelo.Indicadores;

            contenedor.Row(fila =>
            {
                fila.Spacing(9);

                Tarjeta(fila, "TICKETS ATENDIDOS", ind.TotalTickets.ToString(), Azul, IconoTickets, datos =>
                    // los internos estan ocultos tambien en pantalla
                    // datos.Item().AlignCenter().Text($"Llamada {ind.TotalLlamadas}  ·  Correo {ind.TotalCorreos}  ·  Interno {ind.TotalInternos}")
                    datos.Item().AlignCenter().Text($"Llamada {ind.TotalLlamadas}  ·  Correo {ind.TotalCorreos}")
                        .FontSize(7.5f).FontColor(TextoSuave));

                Tarjeta(fila, "EFICIENCIA DE RESOLUCIÓN", Numero(ind.PorcentajeEficiencia) + "%", Verde, IconoEficiencia, datos =>
                {
                    // barra partida: en tiempo, retrasados y en curso
                    datos.Item().Height(4).Row(barra =>
                    {
                        Parte(barra, ind.CerradosEnTiempo, ColorEnTiempo);
                        Parte(barra, ind.CerradosRetrasados, ColorRetrasado);
                        Parte(barra, ind.TotalEnCurso, ColorEnCurso);
                        if (ind.TotalTickets == 0) barra.RelativeItem().Background(Linea);
                    });

                    datos.Item().PaddingTop(4).AlignCenter().Text(texto =>
                    {
                        texto.DefaultTextStyle(e => e.FontSize(7.5f).FontColor(TextoSuave));
                        texto.Span("● ").FontColor(ColorEnTiempo);
                        texto.Span($"{ind.CerradosEnTiempo} en tiempo   ");
                        texto.Span("● ").FontColor(ColorRetrasado);
                        texto.Span($"{ind.CerradosRetrasados} retrasados   ");
                        texto.Span("● ").FontColor(ColorEnCurso);
                        texto.Span($"{ind.TotalEnCurso} en curso");
                    });
                });

                Tarjeta(fila, "TICKETS ESCALADOS", ind.TotalEscalados.ToString(), Morado, IconoEscalados, datos =>
                {
                    string areas = ind.EscaladosPorArea.Any()
                        ? string.Join("  ·  ", ind.EscaladosPorArea.Select(a => $"{a.Key} {a.Value}"))
                        : "Ningún ticket escalado";

                    datos.Item().AlignCenter().Text($"{Numero(ind.PorcentajeEscalados)}% del total de tickets").FontSize(7.5f).FontColor(TextoSuave);
                    datos.Item().PaddingTop(2).AlignCenter().Text(areas).FontSize(7.5f).SemiBold().FontColor(Morado);
                });

                Tarjeta(fila, "AVANCE DE TAREAS Y ACTIVIDADES DIARIAS", Numero(ind.PorcentajeAvancePrograma) + "%", Ambar, IconoTareas, datos =>
                {
                    float avance = (float)Math.Clamp(ind.PorcentajeAvancePrograma, 0, 100);
                    datos.Item().Height(4).Row(barra =>
                    {
                        if (avance > 0) barra.RelativeItem(avance).Background(Ambar);
                        if (avance < 100) barra.RelativeItem(100 - avance).Background(Linea);
                    });
                    datos.Item().PaddingTop(4).AlignCenter().Text($"{ind.TareasResueltas} de {ind.TotalTareas} resueltas").FontSize(7.5f).FontColor(TextoSuave);
                });

                Tarjeta(fila, "TIEMPO PROMEDIO DE RESOLUCIÓN", $"{modelo.PromedioResolucion} {modelo.UnidadResolucion}", Cian, IconoTiempo, datos =>
                {
                    datos.Item().AlignCenter().Text($"Mismo día {Numero(modelo.PorcentajeMismoDia)}%  ·  Más de 3 días {modelo.CerradosTardados}")
                        .FontSize(7.5f).FontColor(TextoSuave);
                    // datos.Item().PaddingTop(2).Text($"Calculado con {modelo.CerradosCalculados} tickets cerrados").AlignCenter().FontSize(7.5f).SemiBold().FontColor(Cian);
                    if (modelo.PromedioConTardados != "")
                    {
                        datos.Item().PaddingTop(2).Text($"Con los de más de 7 días: {modelo.PromedioConTardados}")
                            .AlignCenter().FontSize(7.5f).FontColor(TextoSuave);
                    }
                });
            });
        }

        private static void Parte(RowDescriptor barra, int cantidad, string color)
        {
            if (cantidad > 0) barra.RelativeItem(cantidad).Background(color);
        }

        private static void Tarjeta(RowDescriptor fila, string titulo, string valor, string color, string icono, Action<ColumnDescriptor> detalle)
        {
            fila.RelativeItem()
                .Border(0.75f).BorderColor(BordeRecuadro)
                .CornerRadius(4.5f)
                .Column(tarjeta =>
                {
                    tarjeta.Item().Height(2.25f).Background(color);

                    tarjeta.Item().PaddingVertical(8).PaddingHorizontal(10).Column(datos =>
                    {
                        datos.Item().AlignCenter().Text(titulo).FontSize(7).Bold().LetterSpacing(0.06f).FontColor(TextoSuave);
                        // el icono va a un lado del valor, en un cuadro con su color suave como en pantalla
                        datos.Item().PaddingTop(2).PaddingBottom(4).AlignCenter().Row(renglon =>
                        {
                            renglon.Spacing(6);
                            renglon.AutoItem().AlignMiddle().Width(22).Height(22).Svg(Icono(icono, color));
                            renglon.AutoItem().AlignMiddle().Text(valor).FontSize(20).ExtraBold().FontColor(Texto);
                        });
                        detalle(datos);
                    });
                });
        }

        // icono de 16x16 con margen y fondo del mismo color pero transparente
        private static string Icono(string trazo, string color) =>
            "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"-4 -4 24 24\">" +
            $"<rect x=\"-4\" y=\"-4\" width=\"24\" height=\"24\" rx=\"5\" fill=\"{color}\" fill-opacity=\"0.14\"/>" +
            $"<path fill=\"{color}\" d=\"{trazo}\"/></svg>";

        private static void Panel(IContainer contenedor, string titulo, int contador, float alto, Action<IContainer> grafica)
        {
            contenedor
                .Border(1).BorderColor(BordeRecuadro)
                .CornerRadius(5)
                .Column(panel =>
                {
                    panel.Item().Background(FondoTitulo).BorderBottom(1).BorderColor(BordeRecuadro)
                        .PaddingVertical(6).PaddingHorizontal(10)
                        .AlignCenter()
                        .Text(texto =>
                        {
                            texto.Span(titulo).FontSize(9.5f).Bold().FontColor(ColorTitulo);
                            texto.Span($"   {contador}").FontSize(8.5f).Bold().FontColor(Azul);
                        });

                    panel.Item().Height(alto).Padding(10).Element(grafica);
                });
        }

        // la grafica toma el tamaño del recuadro, sin datos se pone un aviso
        private static void Grafica(IContainer contenedor, int total, Func<float, float, string> dibujar, string sinDatos)
        {
            if (total == 0)
            {
                contenedor.AlignCenter().AlignMiddle().Text(sinDatos).FontColor(TextoTenue);
                return;
            }

            contenedor.Svg(tamano => dibujar(tamano.Width, tamano.Height));
        }

        private static void Observaciones(IContainer contenedor, string observaciones)
        {
            contenedor.ShowEntire().Border(1).BorderColor(BordeRecuadro).CornerRadius(5).Column(columna =>
            {
                columna.Item().Background(FondoTitulo).BorderBottom(1).BorderColor(BordeRecuadro)
                    .PaddingVertical(6).AlignCenter()
                    .Text("Observaciones").FontSize(9.5f).Bold().FontColor(ColorTitulo);

                columna.Item().Padding(9).AlignCenter().Text(observaciones.Trim()).AlignCenter().LineHeight(1.4f);
            });
        }

        private static string Numero(double valor) => valor.ToString("0.#", Invariante);
    }
}
