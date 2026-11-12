using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SigesTI.Web.Models;
using SigesTI.Web.Pages.Shared;

namespace SigesTI.Web.Pages.Actividades
{
    /*
     * PDF del Reporte Diario de Tickets.
     * Mismo diseño que la vista previa de impresión (ReporteTickets.cshtml y la sección 6 de reporte-tickets.css):
     * oficio horizontal, indicadores, concentrado por sistema con sus gráficas, puntos relevantes y detalle.
     */
    public static class ReporteTicketsPdf
    {
        private const string Texto = "#0F172A";
        private const string TextoTabla = "#1E293B";
        private const string TextoTenue = "#64748B";
        private const string FondoEncabezado = "#DBE5FA";
        private const string TextoEncabezado = "#0F368A";
        private const string BordeEncabezado = "#1D4ED8";
        private const string BordeCelda = "#CBD5E1";

        // Devuelve el archivo PDF listo para descargar
        public static byte[] Generar(ReporteTicketsModel modelo, string? puntosRelevantes)
        {
            DateTime fechaReporte = modelo.FechaReporte ?? DateTime.Today;

            return Document.Create(documento =>
            {
                documento.Page(pagina =>
                {
                    // Igual que al imprimir: oficio horizontal con 6 mm de margen
                    pagina.Size(PageSizes.Legal.Landscape());
                    pagina.Margin(6, Unit.Millimetre);

                    pagina.DefaultTextStyle(estilo => estilo
                        .FontFamily("Segoe UI")
                        .FontSize(7)
                        .FontColor(Texto));

                    pagina.Content().Column(columna =>
                    {
                        columna.Item().Element(c => EncabezadoPdf.Encabezado(c, "Reporte Diario de Tickets", fechaReporte));

                        columna.Item().PaddingTop(12).Element(c => TituloSeccion(c, "1. Resumen de Indicadores"));
                        columna.Item().Element(c => TablaIndicadores(c, modelo));

                        columna.Item().PaddingTop(12).Element(c => TituloSeccion(c, "Concentrado del Día por Sistema"));
                        columna.Item().Element(c => Graficas(c, modelo));
                        columna.Item().PaddingTop(8).Element(c => TablaConcentrado(c, modelo));

                        columna.Item().PaddingTop(12).Element(c => TituloSeccion(c, "2. Puntos Relevantes del Día"));
                        columna.Item().Element(c => PuntosRelevantes(c, puntosRelevantes));

                        columna.Item().PaddingTop(12).Element(c => TituloSeccion(c, "Detalle Completo de Tickets"));
                        columna.Item().Element(c => TablaDetalle(c, modelo));
                    });

                    pagina.Footer().Element(EncabezadoPdf.Pie);
                });
            }).GeneratePdf();
        }

        private static void TituloSeccion(IContainer contenedor, string titulo)
        {
            contenedor.PaddingBottom(5).Text(titulo).FontSize(10).Bold().FontColor(Texto);
        }

        /* ------------------------------------------------------------------
           1. INDICADORES: encabezados de colores por grupo y bordes negros
           ------------------------------------------------------------------ */
        private static void TablaIndicadores(IContainer contenedor, ReporteTicketsModel modelo)
        {
            var externos = modelo.SistemasExternos.ToList();
            var internos = modelo.SistemasInternos.ToList();

            contenedor.Table(tabla =>
            {
                tabla.ColumnsDefinition(columnas =>
                {
                    columnas.RelativeColumn(1.6f);
                    int resto = 1 + 4 + externos.Count + internos.Count + 2 + 4 + 2;
                    for (int i = 0; i < resto; i++) columnas.RelativeColumn();
                });

                tabla.Header(encabezado =>
                {
                    CeldaIndicador(encabezado.Cell().RowSpan(2), "#8EA9DB").Text("Tickets").Bold();
                    CeldaIndicador(encabezado.Cell().RowSpan(2), "#8EA9DB").Text("Total").Bold();
                    CeldaIndicador(encabezado.Cell().ColumnSpan(4), "#DB6E6E").Text("Tipo").Bold();
                    if (externos.Any())
                        CeldaIndicador(encabezado.Cell().ColumnSpan((uint)externos.Count), "#A9D18E").Text("Sistemas Externos").Bold();
                    if (internos.Any())
                        CeldaIndicador(encabezado.Cell().ColumnSpan((uint)internos.Count), "#FFD966").Text("Sistema Int.").Bold();
                    CeldaIndicador(encabezado.Cell().ColumnSpan(2), "#FCE4D6").Text("Origen del Ticket").Bold();
                    CeldaIndicador(encabezado.Cell().ColumnSpan(4), "#B4A7D6").Text("Escalados").Bold();
                    CeldaIndicador(encabezado.Cell().ColumnSpan(2), "#FFF2CC").Text("Estatus").Bold();

                    foreach (var titulo in new[] { "Servicio", "Incidencia", "Ajuste", "Mejora" })
                        CeldaIndicador(encabezado.Cell(), "#DB6E6E").Text(titulo).Bold();
                    foreach (var s in externos)
                        CeldaIndicador(encabezado.Cell(), "#A9D18E").Text(s.Nombre).Bold();
                    foreach (var s in internos)
                        CeldaIndicador(encabezado.Cell(), "#FFD966").Text(s.Nombre).Bold();
                    foreach (var titulo in new[] { "Llamada", "Correo" })
                        CeldaIndicador(encabezado.Cell(), "#FCE4D6").Text(titulo).Bold();
                    foreach (var titulo in new[] { "Desarrollo", "Consultoría", "Ventas", "Cobranza" })
                        CeldaIndicador(encabezado.Cell(), "#B4A7D6").Text(titulo).Bold();
                    foreach (var titulo in new[] { "Cerrado", "En Curso" })
                        CeldaIndicador(encabezado.Cell(), "#FFF2CC").Text(titulo).Bold();
                });

                FilaIndicadores(tabla, "Seguimiento", modelo.IndicadoresSeguimiento, externos, internos);
                FilaIndicadores(tabla, "Resumen del Día", modelo.IndicadoresDia, externos, internos);
            });
        }

        private static void FilaIndicadores(TableDescriptor tabla, string titulo, ReporteTicketsModel.IndicadoresTicketsDto d,
            List<SistemaTicket> externos, List<SistemaTicket> internos)
        {
            // Las dos primeras columnas van en azul claro y negritas
            CeldaIndicador(tabla.Cell(), "#D9E1F2").Text(titulo).Bold();
            CeldaIndicador(tabla.Cell(), "#D9E1F2").Text(d.Total.ToString()).Bold();

            var valores = new List<int> { d.Servicio, d.Incidencia, d.Ajuste, d.Mejora };
            valores.AddRange(externos.Select(s => d.PorSistema.GetValueOrDefault(s.Nombre)));
            valores.AddRange(internos.Select(s => d.PorSistema.GetValueOrDefault(s.Nombre)));
            valores.AddRange(new[] { d.Llamada, d.Correo, d.EscaladoDesarrollo, d.EscaladoConsultoria, d.EscaladoVentas, d.EscaladoCobranza });

            foreach (int valor in valores)
                CeldaIndicador(tabla.Cell(), Colors.White).Text(valor.ToString());

            CeldaIndicador(tabla.Cell(), Colors.White).Text(d.Cerrado.ToString()).Bold();
            CeldaIndicador(tabla.Cell(), Colors.White).Text(d.EnCurso.ToString()).Bold();
        }

        private static IContainer CeldaIndicador(IContainer celda, string fondo)
        {
            return celda
                .Border(0.75f).BorderColor(Colors.Black)
                .Background(fondo)
                .PaddingVertical(2.25f).PaddingHorizontal(1.5f)
                .AlignCenter().AlignMiddle()
                .DefaultTextStyle(e => e.FontSize(7).FontColor(Colors.Black));
        }

        /* ------------------------------------------------------------------
           GRÁFICAS DEL CONCENTRADO (mismo SVG que la vista previa)
           ------------------------------------------------------------------ */
        private static void Graficas(IContainer contenedor, ReporteTicketsModel modelo)
        {
            var concentrado = modelo.ConcentradoSistemas;

            var partesSistemas = concentrado
                .Select(s =>
                {
                    var catalogo = SistemaTicket.Buscar(modelo.Sistemas, s.Sistema);
                    return new ParteGrafica(s.Sistema, s.Total, catalogo?.ColorFondo ?? "#64748B", catalogo?.ColorTexto ?? "#FFFFFF");
                })
                .ToList();

            var seriesEstatus = new List<SerieGrafica>
            {
                new("Tiempo y forma", "#34D399", "#0F172A", concentrado.Select(s => s.TiempoForma).ToList()),
                new("Atrasados", "#818CF8", "#0F172A", concentrado.Select(s => s.CerradosAtrasados).ToList()),
                new("En curso", "#C8956B", "#0F172A", concentrado.Select(s => s.EnCurso).ToList())
            };

            contenedor.ShowEntire().Row(fila =>
            {
                fila.Spacing(6);

                fila.RelativeItem().Element(c => RecuadroGrafica(c, "Distribución por sistema", concentrado.Any(),
                    (an, al) => GraficasSvg.Dona(an, al, partesSistemas, totalAlCentro: true, conCantidad: true, donaAlCentro: true)));

                fila.RelativeItem().Element(c => RecuadroGrafica(c, "Estatus de atención por sistema", concentrado.Any(),
                    (an, al) => GraficasSvg.BarrasApiladas(an, al, concentrado.Select(s => s.Sistema).ToList(), seriesEstatus, "Tickets")));
            });
        }

        private static void RecuadroGrafica(IContainer contenedor, string titulo, bool hayDatos, Func<float, float, string> dibujar)
        {
            contenedor
                .Border(0.75f).BorderColor("#BFDBFE")
                .CornerRadius(4.5f)
                .Column(recuadro =>
                {
                    recuadro.Item().Background("#EFF6FF").BorderBottom(0.75f).BorderColor("#BFDBFE")
                        .PaddingVertical(4).AlignCenter()
                        .Text(titulo).FontSize(8.5f).Bold().FontColor("#1E40AF");

                    var area = recuadro.Item().Height(150).PaddingVertical(6).PaddingHorizontal(8);

                    if (hayDatos)
                        area.Svg(tamano => dibujar(tamano.Width, tamano.Height));
                    else
                        area.AlignCenter().AlignMiddle().Text("Sin tickets para la fecha seleccionada").FontColor(TextoTenue);
                });
        }

        /* ------------------------------------------------------------------
           TABLA DEL CONCENTRADO POR SISTEMA
           ------------------------------------------------------------------ */
        private static void TablaConcentrado(IContainer contenedor, ReporteTicketsModel modelo)
        {
            var concentrado = modelo.ConcentradoSistemas;

            contenedor.Table(tabla =>
            {
                tabla.ColumnsDefinition(columnas =>
                {
                    columnas.RelativeColumn(17);
                    for (int i = 0; i < 11; i++) columnas.RelativeColumn(83f / 11);
                });

                tabla.Header(encabezado =>
                {
                    EncabezadoAzul(encabezado.Cell().RowSpan(2), "SISTEMA", 6);
                    EncabezadoAzul(encabezado.Cell().RowSpan(2), "TOTAL", 6);
                    EncabezadoAzul(encabezado.Cell().ColumnSpan(3), "TIPO", 6);
                    EncabezadoAzul(encabezado.Cell().ColumnSpan(3), "ORIGEN", 6);
                    EncabezadoAzul(encabezado.Cell().ColumnSpan(3), "ESTATUS", 6);
                    EncabezadoAzul(encabezado.Cell().RowSpan(2), "% EN TIEMPO", 6);

                    foreach (var titulo in new[] { "INCIDENCIAS", "SERVICIOS", "OTROS", "TELÉFONO", "CORREO", "INTERNO", "TIEMPO Y FORMA", "ATRASADOS", "EN CURSO" })
                        EncabezadoAzul(encabezado.Cell(), titulo, 6);
                });

                if (!concentrado.Any())
                {
                    CeldaDetalle(tabla.Cell().ColumnSpan(12), Colors.White)
                        .Text("No hay datos de concentrado para mostrar.").FontColor(TextoTenue);
                    return;
                }

                foreach (var s in concentrado.Append(modelo.ConcentradoTotal))
                {
                    bool esTotal = s == modelo.ConcentradoTotal;
                    string fondo = esTotal ? "#E2E8F0" : Colors.White;

                    if (esTotal)
                        CeldaDetalle(tabla.Cell(), fondo).Text("TOTAL").Bold();
                    else
                        CeldaDetalle(tabla.Cell(), fondo).Element(c => InsigniaSistema(c, modelo, s.Sistema, 6.5f));

                    CeldaDetalle(tabla.Cell(), fondo).Text(s.Total.ToString()).Bold();

                    foreach (int valor in new[] { s.Incidencias, s.Servicios, s.Otros, s.Telefono, s.Correo, s.Interno })
                    {
                        var texto = CeldaDetalle(tabla.Cell(), fondo).Text(valor.ToString());
                        if (esTotal) texto.Bold();
                    }

                    CeldaDetalle(tabla.Cell(), fondo).Element(c => Insignia(c, s.TiempoForma.ToString(), "#DCFCE7", "#166534", "#BBF7D0", 6.5f));
                    CeldaDetalle(tabla.Cell(), fondo).Element(c => Insignia(c, s.CerradosAtrasados.ToString(), "#E0E7FF", "#3730A3", "#C7D2FE", 6.5f));
                    CeldaDetalle(tabla.Cell(), fondo).Element(c => Insignia(c, s.EnCurso.ToString(), "#FEF9C3", "#854D0E", "#FEF08A", 6.5f));

                    var porcentaje = CeldaDetalle(tabla.Cell(), fondo)
                        .Text(s.PorcentajeEnTiempo.HasValue ? s.PorcentajeEnTiempo + "%" : "—");
                    if (esTotal) porcentaje.Bold();
                }
            });
        }

        /* ------------------------------------------------------------------
           2. PUNTOS RELEVANTES: recuadro gris con raya azul a la izquierda
           ------------------------------------------------------------------ */
        private static void PuntosRelevantes(IContainer contenedor, string? puntos)
        {
            string texto = string.IsNullOrWhiteSpace(puntos) ? "Sin observaciones registradas." : puntos.Trim();

            contenedor
                .Border(0.75f).BorderColor("#E2E8F0")
                .BorderLeft(3).BorderColor("#0284C7")
                .CornerRadius(3)
                .Background("#F1F5F9")
                .PaddingVertical(6).PaddingHorizontal(7.5f)
                .Text(texto).FontSize(9).LineHeight(1.35f);
        }

        /* ------------------------------------------------------------------
           DETALLE COMPLETO DE TICKETS (17 columnas)
           ------------------------------------------------------------------ */
        private static void TablaDetalle(IContainer contenedor, ReporteTicketsModel modelo)
        {
            // Mismos anchos (%) que la vista previa
            float[] anchos = { 4, 4, 3, 3, 6.5f, 3.5f, 2.5f, 3.5f, 3.5f, 5, 3, 3.5f, 15.83f, 15.83f, 15.83f, 3.5f, 4 };
            string[] titulos =
            {
                "FECHA DE APERTURA", "FECHA DE SOLUCIÓN", "HORA DEL REPORTE", "NO. DE CLIENTE", "NOMBRE DEL CLIENTE",
                "EJECUTIVO", "TICKET", "ESTATUS", "CONTACTO", "SISTEMA", "ENTRADA", "TIPO",
                "DESCRIPCIÓN", "COMENTARIOS", "SOLUCIÓN", "ESCALADO", "ÁREA ESCALADA"
            };

            contenedor.Table(tabla =>
            {
                tabla.ColumnsDefinition(columnas =>
                {
                    foreach (float ancho in anchos) columnas.RelativeColumn(ancho);
                });

                // El encabezado se repite en cada hoja
                tabla.Header(encabezado =>
                {
                    foreach (var titulo in titulos) EncabezadoAzul(encabezado.Cell(), titulo, 5.8f);
                });

                if (!modelo.ListaTickets.Any())
                {
                    CeldaDetalle(tabla.Cell().ColumnSpan(17), Colors.White)
                        .Text("No hay tickets registrados en esta fecha.").FontColor(TextoTenue);
                    return;
                }

                foreach (var item in modelo.ListaTickets)
                {
                    string clave = modelo.ClaveCliente(item.Cliente);
                    string fondo = Colors.White;

                    CeldaDetalle(tabla.Cell(), fondo).Text(item.FechaEntrada.ToString("dd/MM/yyyy"));
                    CeldaDetalle(tabla.Cell(), fondo).Text(item.FechaSolucion?.ToString("dd/MM/yyyy") ?? "—");
                    CeldaDetalle(tabla.Cell(), fondo).Text(item.Hora ?? "");
                    CeldaDetalle(tabla.Cell(), fondo).Text(clave == "" ? "—" : clave);
                    CeldaDetalle(tabla.Cell(), fondo).Text(item.Cliente ?? "").Bold();
                    CeldaDetalle(tabla.Cell(), fondo).Text(item.Ejecutivo ?? "");
                    CeldaDetalle(tabla.Cell(), fondo).Text(item.NumeroTicket ?? "").Bold();

                    if (modelo.EstatusActual(item) == "Cerrado")
                        CeldaDetalle(tabla.Cell(), fondo).Element(c => Insignia(c, "Cerrado", "#DCFCE7", "#166534", "#BBF7D0", 6));
                    else
                        CeldaDetalle(tabla.Cell(), fondo).Element(c => Insignia(c, "En curso", "#FEF9C3", "#854D0E", "#FEF08A", 6));

                    CeldaDetalle(tabla.Cell(), fondo).Text(item.Reporto ?? "");
                    CeldaDetalle(tabla.Cell(), fondo).Element(c => InsigniaSistema(c, modelo, item.Sistema, 6));
                    CeldaDetalle(tabla.Cell(), fondo).Text(item.Origen ?? "");
                    CeldaDetalle(tabla.Cell(), fondo).Text(item.Tipo ?? "");
                    CeldaTextoLargo(tabla.Cell(), item.Descripcion);
                    CeldaTextoLargo(tabla.Cell(), item.Comentarios);
                    CeldaTextoLargo(tabla.Cell(), item.Solucion);
                    CeldaDetalle(tabla.Cell(), fondo).Text(item.Escalado ? "Sí" : "No");
                    CeldaDetalle(tabla.Cell(), fondo).Text(string.IsNullOrEmpty(item.AreaEscalada) ? "Ninguna" : item.AreaEscalada);
                }
            });
        }

        /* ------------------------------------------------------------------
           CELDAS E INSIGNIAS COMUNES
           ------------------------------------------------------------------ */
        private static void EncabezadoAzul(IContainer celda, string titulo, float tamano)
        {
            celda
                .Border(0.75f).BorderColor(BordeEncabezado)
                .Background(FondoEncabezado)
                .PaddingVertical(3).PaddingHorizontal(1.5f)
                .AlignCenter().AlignMiddle()
                .Text(titulo).FontSize(tamano).Bold().FontColor(TextoEncabezado);
        }

        // Las celdas blancas no llevan borde superior ni fondo: la línea de arriba la pone el encabezado
        // o la fila anterior, y así no tapan la línea azul de abajo del encabezado
        private static IContainer CeldaDetalle(IContainer celda, string fondo)
        {
            bool esBlanca = fondo == (string)Colors.White;

            var conBorde = esBlanca
                ? celda.BorderLeft(0.75f).BorderRight(0.75f).BorderBottom(0.75f).BorderColor(BordeCelda)
                : celda.Border(0.75f).BorderColor(BordeCelda).Background(fondo);

            return conBorde
                .PaddingVertical(2.25f).PaddingHorizontal(1.5f)
                .AlignCenter().AlignMiddle()
                .DefaultTextStyle(e => e.FontSize(6.5f).FontColor(TextoTabla));
        }

        // Descripción, comentarios y solución: alineados a la izquierda y respetando los saltos de línea
        private static void CeldaTextoLargo(IContainer celda, string? texto)
        {
            celda
                .BorderLeft(0.75f).BorderRight(0.75f).BorderBottom(0.75f).BorderColor(BordeCelda)
                .PaddingVertical(2.25f).PaddingHorizontal(2.25f)
                .AlignMiddle()
                .Text(texto ?? "").FontSize(6.5f).FontColor(TextoTabla);
        }

        private static void Insignia(IContainer contenedor, string texto, string fondo, string color, string borde, float tamano)
        {
            contenedor
                .Border(0.75f).BorderColor(borde)
                .CornerRadius(2.25f)
                .Background(fondo)
                .PaddingHorizontal(3).PaddingVertical(0.75f)
                .Text(texto).FontSize(tamano).Bold().FontColor(color);
        }

        // Nombre del sistema con los colores del catálogo; si ya no existe, en gris
        private static void InsigniaSistema(IContainer contenedor, ReporteTicketsModel modelo, string? sistema, float tamano)
        {
            var catalogo = SistemaTicket.Buscar(modelo.Sistemas, sistema);

            contenedor
                .Border(0.75f).BorderColor("#D4D4D4")
                .CornerRadius(3)
                .Background(catalogo?.ColorFondo ?? "#64748B")
                .PaddingHorizontal(2.25f).PaddingVertical(1.5f)
                .AlignCenter()
                .Text(sistema ?? "").FontSize(tamano).Bold().FontColor(catalogo?.ColorTexto ?? "#FFFFFF");
        }
    }
}
