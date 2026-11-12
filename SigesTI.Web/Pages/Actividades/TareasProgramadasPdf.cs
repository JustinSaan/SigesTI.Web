using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SigesTI.Web.Pages.Shared;

namespace SigesTI.Web.Pages.Actividades
{
    /*
     * PDF del Reporte de Tareas Programadas Generales.
     * Recibe lo mismo que se ve en la vista previa (lo manda tareasprogramadas.js)
     * y lo arma con QuestPDF, así el texto queda como texto y no como imagen.
     */
    public static class TareasProgramadasPdf
    {
        // Colores del reporte (los mismos de la vista previa en tareasg.css)
        private const string AzulOscuro = "#0F172A";
        private const string Celeste = "#0284C7";
        private const string Verde = "#15803D";
        private const string Ambar = "#D97706";
        private const string Turquesa = "#0D9488";
        private const string Texto = "#1E293B";
        private const string TextoSuave = "#64748B";
        private const string Linea = "#E2E8F0";
        private const string FondoSuave = "#F8FAFC";
        private const string FondoFila = "#F1F5F9";

        // Tabla con los mismos tonos que el Reporte de Tickets
        private const string FondoEncabezado = "#DBE5FA";
        private const string TextoEncabezado = "#0F368A";
        private const string BordeEncabezado = "#1D4ED8";
        private const string BordeCelda = "#CBD5E1";

        public class DatosReporte
        {
            public string? Comentarios { get; set; }
            public DatosCampana? Campana { get; set; }
            public List<FilaTarea> Tareas { get; set; } = new();
        }

        public class DatosCampana
        {
            public string Titulo { get; set; } = "";
            public string Total { get; set; } = "";
            public string Finalizadas { get; set; } = "";
            public string Pendientes { get; set; } = "";
            public string EnCurso { get; set; } = "";
            public string Porcentaje { get; set; } = "";
            public string ContactadosHoy { get; set; } = "";
        }

        public class FilaTarea
        {
            public string Numero { get; set; } = "";
            public string Tarea { get; set; } = "";
            public string Tipo { get; set; } = "";
            public string Asignado { get; set; } = "";
            public string FechaSolicitud { get; set; } = "";
            public string FechaRealizacion { get; set; } = "";
            public string Objetivo { get; set; } = "";
            public string Observaciones { get; set; } = "";
            public string Estatus { get; set; } = "";
        }

        public static byte[] Generar(DatosReporte datos, DateTime fecha)
        {
            return Document.Create(documento =>
            {
                documento.Page(pagina =>
                {
                    pagina.Size(PageSizes.Letter.Landscape());
                    pagina.Margin(8, Unit.Millimetre);

                    pagina.DefaultTextStyle(estilo => estilo
                        .FontFamily("Segoe UI")
                        .FontSize(7)
                        .LineHeight(1.3f)
                        .FontColor(Texto));

                    pagina.Content().Column(columna =>
                    {
                        columna.Item().Element(c => EncabezadoPdf.Encabezado(c, "Reporte de Tareas Programadas Generales", fecha));
                        columna.Item().PaddingTop(14).Element(c => Resumen(c, datos.Tareas));

                        if (!string.IsNullOrWhiteSpace(datos.Comentarios))
                        {
                            columna.Item().PaddingTop(10).Element(c => Comentarios(c, datos.Comentarios));
                        }

                        if (datos.Campana != null)
                        {
                            columna.Item().PaddingTop(10).Element(c => Campana(c, datos.Campana));
                        }

                        columna.Item().PaddingTop(12).Element(TituloSeccion);
                        columna.Item().PaddingTop(5).Element(c => Tabla(c, datos.Tareas));
                    });

                    pagina.Footer().Element(EncabezadoPdf.Pie);
                });
            }).GeneratePdf();
        }

        /* ------------------------------------------------------------------
           RESUMEN: total y un recuadro por estatus
           ------------------------------------------------------------------ */
        private static void Resumen(IContainer contenedor, List<FilaTarea> tareas)
        {
            contenedor.Row(fila =>
            {
                fila.Spacing(6);

                RecuadroResumen(fila, tareas.Count, "TOTAL DE TAREAS", AzulOscuro);
                RecuadroResumen(fila, tareas.Count(t => t.Estatus == "Pendiente"), "PENDIENTES", Ambar);
                RecuadroResumen(fila, tareas.Count(t => t.Estatus == "En Curso"), "EN CURSO", Celeste);
                RecuadroResumen(fila, tareas.Count(t => t.Estatus == "Resuelta"), "RESUELTAS", Verde);
            });
        }

        private static void RecuadroResumen(RowDescriptor fila, int valor, string titulo, string color)
        {
            fila.RelativeItem()
                .Border(0.75f).BorderColor(Linea)
                .CornerRadius(4)
                .Background(FondoSuave)
                .Column(recuadro =>
                {
                    recuadro.Item().Height(2.25f).Background(color);

                    recuadro.Item().PaddingVertical(4.5f).PaddingHorizontal(7.5f).Column(datos =>
                    {
                        datos.Item().Text(titulo).FontSize(6.5f).Bold().LetterSpacing(0.04f).FontColor(TextoSuave);
                        datos.Item().Text(valor.ToString()).FontSize(14).ExtraBold().LineHeight(1.1f).FontColor(color);
                    });
                });
        }

        /* ------------------------------------------------------------------
           COMENTARIOS ADICIONALES Y CAMPAÑA
           ------------------------------------------------------------------ */
        private static void Comentarios(IContainer contenedor, string texto)
        {
            Bloque(contenedor, Celeste, bloque =>
            {
                bloque.Item().Text("COMENTARIOS ADICIONALES").FontSize(7.5f).ExtraBold().LetterSpacing(0.05f).FontColor(AzulOscuro);
                bloque.Item().PaddingTop(3).Text(texto).FontSize(7.5f).FontColor("#334155");
            });
        }

        private static void Campana(IContainer contenedor, DatosCampana campana)
        {
            Bloque(contenedor, Turquesa, bloque =>
            {
                bloque.Item().Text(campana.Titulo.ToUpper()).FontSize(7.5f).ExtraBold().LetterSpacing(0.05f).FontColor(AzulOscuro);

                bloque.Item().PaddingTop(4).Table(tabla =>
                {
                    tabla.ColumnsDefinition(c =>
                    {
                        for (int i = 0; i < 6; i++) c.RelativeColumn();
                    });

                    string[] titulos = { "TOTAL CLIENTES", "ENCUESTAS FINALIZADAS", "SEGUIMIENTO PENDIENTE", "ENCUESTAS EN CURSO", "PORCENTAJE", "CONTACTADOS HOY" };
                    foreach (var titulo in titulos)
                    {
                        tabla.Cell().Border(0.75f).BorderColor("#99F6E4").Background("#CCFBF1")
                            .Padding(3).AlignCenter()
                            .Text(titulo).FontSize(6.5f).Bold().FontColor("#115E59");
                    }

                    string[] valores = { campana.Total, campana.Finalizadas, campana.Pendientes, campana.EnCurso, campana.Porcentaje, campana.ContactadosHoy };
                    foreach (var valor in valores)
                    {
                        tabla.Cell().Border(0.75f).BorderColor(Linea).Background(Colors.White)
                            .Padding(3).AlignCenter()
                            .Text(valor).FontSize(9).ExtraBold().FontColor(AzulOscuro);
                    }
                });
            });
        }

        // Recuadro gris con una franja de color a la izquierda
        private static void Bloque(IContainer contenedor, string color, Action<ColumnDescriptor> contenido)
        {
            contenedor
                .ShowEntire()
                .Border(0.75f).BorderColor(Linea)
                .CornerRadius(4)
                .Background(FondoSuave)
                .Row(fila =>
                {
                    fila.ConstantItem(3).Background(color);
                    fila.RelativeItem().PaddingVertical(6).PaddingHorizontal(9).Column(contenido);
                });
        }

        /* ------------------------------------------------------------------
           TABLA DE TAREAS
           ------------------------------------------------------------------ */
        private static void TituloSeccion(IContainer contenedor)
        {
            contenedor
                .BorderBottom(1.5f).BorderColor(Celeste)
                .PaddingBottom(3)
                .Text("PROGRAMA GENERAL DE ACTIVIDADES").FontSize(8).ExtraBold().LetterSpacing(0.06f).FontColor(AzulOscuro);
        }

        private static void Tabla(IContainer contenedor, List<FilaTarea> tareas)
        {
            if (!tareas.Any())
            {
                contenedor.Border(0.75f).BorderColor(BordeCelda).Padding(12).AlignCenter()
                    .Text("No hay tareas para mostrar en el reporte.").FontColor(TextoSuave);
                return;
            }

            contenedor.Table(tabla =>
            {
                // Mismos anchos que la vista previa (en porcentaje)
                tabla.ColumnsDefinition(c =>
                {
                    c.RelativeColumn(3);   // #
                    c.RelativeColumn(13);  // Tarea
                    c.RelativeColumn(8);   // Tipo
                    c.RelativeColumn(10);  // Persona asignada
                    c.RelativeColumn(7);   // Fecha solicitud
                    c.RelativeColumn(7);   // Fecha realización
                    c.RelativeColumn(22);  // Objetivo
                    c.RelativeColumn(23);  // Observaciones
                    c.RelativeColumn(7);   // Estatus
                });

                // El encabezado se repite en cada hoja
                tabla.Header(encabezado =>
                {
                    string[] titulos = { "#", "TAREA / PENDIENTE", "TIPO", "PERSONA ASIGNADA", "FECHA SOLICITUD", "FECHA REALIZACIÓN", "OBJETIVO", "OBSERVACIONES", "ESTATUS" };

                    foreach (var titulo in titulos)
                    {
                        encabezado.Cell()
                            .Border(0.75f).BorderColor(BordeEncabezado)
                            .Background(FondoEncabezado)
                            .PaddingVertical(5).PaddingHorizontal(3)
                            .AlignCenter().AlignMiddle()
                            .Text(titulo).FontSize(6.5f).Bold().FontColor(TextoEncabezado);
                    }
                });

                for (int i = 0; i < tareas.Count; i++)
                {
                    var t = tareas[i];
                    string fondo = i % 2 == 1 ? FondoFila : Colors.White;

                    Celda(tabla, fondo).AlignCenter().Text(t.Numero).Bold().FontColor(Celeste);
                    Celda(tabla, fondo).AlignCenter().Text(t.Tarea).Bold();
                    Celda(tabla, fondo).AlignCenter().Text(t.Tipo);
                    Celda(tabla, fondo).AlignCenter().Text(t.Asignado);
                    Celda(tabla, fondo).AlignCenter().Text(t.FechaSolicitud);
                    Celda(tabla, fondo).AlignCenter().Text(t.FechaRealizacion);
                    Celda(tabla, fondo).Text(t.Objetivo);
                    Celda(tabla, fondo).Text(t.Observaciones);
                    Celda(tabla, fondo).AlignCenter().Element(c => Estatus(c, t.Estatus));
                }
            });
        }

        // ShowEntire evita que una fila se parta entre dos hojas
        private static IContainer Celda(TableDescriptor tabla, string fondo)
        {
            return tabla.Cell()
                .ShowEntire()
                .Background(fondo)
                .Border(0.75f).BorderColor(BordeCelda)
                .PaddingVertical(4).PaddingHorizontal(3)
                .AlignMiddle();
        }

        // Estatus en una etiqueta redonda con los colores de la pantalla
        private static void Estatus(IContainer contenedor, string estatus)
        {
            (string fondo, string texto, string borde) = estatus switch
            {
                "Resuelta" => ("#DCFCE7", "#166534", "#86EFAC"),
                "En Curso" => ("#DBEAFE", "#1E40AF", "#93C5FD"),
                _ => ("#FEF3C7", "#92400E", "#FCD34D")
            };

            contenedor
                .Border(0.75f).BorderColor(borde)
                .CornerRadius(7)
                .Background(fondo)
                .PaddingVertical(1.5f).PaddingHorizontal(5)
                .Text(estatus).FontSize(6.5f).Bold().FontColor(texto);
        }
    }
}
