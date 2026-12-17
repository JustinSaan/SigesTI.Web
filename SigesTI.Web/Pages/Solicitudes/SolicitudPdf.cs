using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SigesTI.Web.Models;
using SigesTI.Web.Pages.Shared;

namespace SigesTI.Web.Pages.Solicitudes
{
    // mismo diseño que el formato del requerimiento (css/Reportes/reporte-solicitudes.css)
    public static class SolicitudPdf
    {
        private const string AzulOscuro = "#0F2A52";
        private const string Azul = "#2563EB";
        private const string Texto = "#0F172A";
        private const string TextoSuave = "#475569";
        private const string TextoTenue = "#94A3B8";
        private const string Linea = "#E2E8F0";
        private const string FondoSuave = "#F8FAFC";

        public static byte[] Generar(FormatoModel modelo)
        {
            var sol = modelo.Solicitud;
            var cultura = new CultureInfo("es-MX");

            return Document.Create(documento =>
            {
                documento.Page(pagina =>
                {
                    // igual que al imprimir: carta con 12 mm de margen
                    pagina.Size(PageSizes.Letter);
                    pagina.MarginHorizontal(12, Unit.Millimetre);
                    pagina.MarginTop(12, Unit.Millimetre);
                    pagina.MarginBottom(10, Unit.Millimetre);

                    pagina.DefaultTextStyle(estilo => estilo
                        .FontFamily("Segoe UI")
                        .FontSize(9)
                        .LineHeight(1.4f)
                        .FontColor(Texto));

                    pagina.Content().Column(columna =>
                    {
                        columna.Item().Element(c => EncabezadoPdf.Encabezado(c, "Requerimiento #" + modelo.Folio, modelo.FechaGeneracion));

                        // datos del solicitante
                        var solicitante = new List<(string, string)>
                        {
                            ("Nombre", sol.Personal?.Nombre ?? "N/A"),
                            ("Área", sol.Personal?.Area ?? "N/A")
                        };
                        if (!string.IsNullOrWhiteSpace(sol.PuestoSolicitante)) solicitante.Add(("Puesto", sol.PuestoSolicitante));
                        if (!string.IsNullOrWhiteSpace(sol.CorreoSolicitante)) solicitante.Add(("Correo electrónico", sol.CorreoSolicitante));
                        if (modelo.TieneResponsable) solicitante.Add(("Responsable del área", modelo.ResponsableArea));

                        columna.Item().Element(c => Seccion(c, "Datos del solicitante", s => Ficha(s.Item(), solicitante)));

                        // control y asignacion, el estatus va con su punto de color
                        var control = new List<(string, string)> { ("Fecha de ingreso", sol.FechaIngreso.ToString("dd/MM/yyyy")), ("Estatus", "") };
                        if (modelo.TieneEntrega) control.Add(("Fecha de realización", sol.FechaEntrega!.Value.ToString("dd/MM/yyyy")));
                        if (!string.IsNullOrEmpty(sol.EjecutivoAsignado)) control.Add(("Persona asignada", sol.EjecutivoAsignado));
                        if (!string.IsNullOrEmpty(sol.AutorizaAdmin)) control.Add(("Autoriza", sol.AutorizaAdmin));
                        if (sol.FechaAutorizacion.HasValue) control.Add(("Autorizado", sol.FechaAutorizacion.Value.ToString("dd/MM/yyyy hh:mm tt", cultura)));

                        columna.Item().Element(c => Seccion(c, "Control y asignación", s => Ficha(s.Item(), control, sol.Estatus)));

                        if (modelo.Descripcion != "")
                        {
                            columna.Item().Element(c => Seccion(c, "Descripción del requisito", s =>
                                Caja(s.Item()).Text(modelo.Descripcion)));
                        }

                        if (modelo.HayConfiguraciones)
                        {
                            columna.Item().Element(c => Seccion(c, "Sistemas y configuraciones", s =>
                            {
                                if (modelo.Sistemas.Any())
                                {
                                    s.Item().Inlined(etiquetas =>
                                    {
                                        etiquetas.Spacing(4.5f);
                                        foreach (var sistema in modelo.Sistemas)
                                        {
                                            etiquetas.Item()
                                                .Border(0.75f).BorderColor("#BFDBFE").CornerRadius(8).Background("#EFF6FF")
                                                .PaddingVertical(2).PaddingHorizontal(7.5f)
                                                .Text(sistema).FontSize(8.25f).Bold().FontColor(AzulOscuro);
                                        }
                                    });
                                }

                                var config = new List<(string, string)>();
                                if (!string.IsNullOrWhiteSpace(sol.NuevaUnidadRed)) config.Add(("Nueva unidad de red", sol.NuevaUnidadRed));
                                if (!string.IsNullOrWhiteSpace(sol.DetalleImpresora)) config.Add(("Configurar impresora", sol.DetalleImpresora));

                                if (config.Any())
                                {
                                    s.Item().PaddingTop(modelo.Sistemas.Any() ? 7.5f : 0).Element(c => Ficha(c, config));
                                }
                            }));
                        }

                        if (modelo.Seguimiento.Any())
                        {
                            columna.Item().Element(c => Seccion(c, "Seguimiento", s =>
                            {
                                s.Spacing(6);
                                foreach (var comentario in modelo.Seguimiento)
                                {
                                    s.Item().ShowEntire()
                                        .BorderLeft(2.25f).BorderColor(Azul).Background(FondoSuave)
                                        .PaddingVertical(6).PaddingHorizontal(9)
                                        .Column(caja =>
                                        {
                                            if (comentario.Autor != null)
                                            {
                                                caja.Item().PaddingBottom(3).Row(fila =>
                                                {
                                                    fila.RelativeItem().Text(comentario.Autor).FontSize(7.5f).Bold().FontColor(AzulOscuro);
                                                    fila.AutoItem().Text(comentario.Fecha ?? "").FontSize(7.5f).FontColor(TextoTenue);
                                                });
                                            }
                                            caja.Item().Text(comentario.Texto);
                                        });
                                }
                            }));
                        }

                        // firmas
                        columna.Item().PaddingTop(2).ShowEntire().Row(fila =>
                        {
                            fila.Spacing(21);
                            Firma(fila.RelativeItem(), string.IsNullOrEmpty(sol.AutorizaAdmin) ? " " : sol.AutorizaAdmin, "Autoriza", sol.FirmaAutoriza);
                            Firma(fila.RelativeItem(), modelo.TieneResponsable ? modelo.ResponsableArea : " ", "Responsable del área", sol.FirmaResponsable);
                            Firma(fila.RelativeItem(), string.IsNullOrEmpty(sol.EjecutivoAsignado) ? " " : sol.EjecutivoAsignado, modelo.AreaEntrega, sol.FirmaSoporte);
                        });
                    });

                    pagina.Footer().PaddingTop(10).Element(EncabezadoPdf.Pie);
                });
            }).GeneratePdf();
        }

        // titulo con linea azul y su contenido debajo
        private static void Seccion(IContainer contenedor, string titulo, Action<ColumnDescriptor> contenido)
        {
            contenedor.PaddingTop(13.5f).Column(columna =>
            {
                columna.Item().PaddingBottom(7.5f).BorderBottom(1.5f).BorderColor(Azul).PaddingBottom(4.5f)
                    .Text(titulo.ToUpper()).FontSize(8.25f).ExtraBold().LetterSpacing(0.07f).FontColor(AzulOscuro);

                contenido(columna);
            });
        }

        private static IContainer Caja(IContainer contenedor)
        {
            return contenedor.Border(0.75f).BorderColor(Linea).CornerRadius(4.5f).Background(FondoSuave)
                .PaddingVertical(7.5f).PaddingHorizontal(9);
        }

        // recuadros con etiqueta y valor, uno junto a otro
        private static void Ficha(IContainer contenedor, List<(string Titulo, string Valor)> datos, string? estatus = null)
        {
            contenedor.Inlined(ficha =>
            {
                ficha.Spacing(4.5f);
                foreach (var (titulo, valor) in datos)
                {
                    ficha.Item().MinWidth(90)
                        .Border(0.75f).BorderColor(Linea).CornerRadius(4.5f).Background(FondoSuave)
                        .PaddingVertical(3.75f).PaddingHorizontal(7.5f)
                        .Column(dato =>
                        {
                            dato.Item().Text(titulo.ToUpper()).FontSize(6.75f).Bold().LetterSpacing(0.07f).FontColor(TextoTenue);

                            if (titulo == "Estatus" && estatus != null)
                            {
                                dato.Item().PaddingTop(1.5f).Element(c => Estatus(c, estatus));
                            }
                            else
                            {
                                dato.Item().PaddingTop(1.5f).Text(valor).SemiBold();
                            }
                        });
                }
            });
        }

        private static void Estatus(IContainer contenedor, string estatus)
        {
            string color = estatus switch
            {
                EstatusSolicitud.PorAutorizar => "#7E22CE",
                EstatusSolicitud.Resuelto => "#15803D",
                _ => "#B45309"
            };

            contenedor.Row(fila =>
            {
                fila.Spacing(4.5f);
                fila.AutoItem().AlignMiddle().Width(5.25f).Height(5.25f).CornerRadius(2.6f).Background(color);
                fila.AutoItem().Text(EstatusSolicitud.Texto(estatus)).Bold().FontColor(color);
            });
        }

        // el espacio de 40 sobre la linea va en las tres para que queden parejas; ahi se dibuja la firma si la hay
        private static void Firma(IContainer contenedor, string nombre, string etiqueta, string? imagen)
        {
            contenedor.Column(firma =>
            {
                var espacio = firma.Item().Height(40).AlignCenter().AlignBottom();
                if (string.IsNullOrEmpty(imagen)) { /* sin firma: queda el espacio en blanco */ }
                else if (FirmaSvg.EsSvg(imagen)) espacio.Svg(imagen).FitArea();
                else espacio.Image(Convert.FromBase64String(imagen)).FitArea(); // firmas guardadas antes como png

                firma.Item().BorderTop(0.75f).BorderColor(TextoSuave).PaddingTop(6).Column(texto =>
                {
                    texto.Item().AlignCenter().Text(nombre).FontSize(8.25f).Bold();
                    texto.Item().AlignCenter().Text(etiqueta.ToUpper()).FontSize(7.5f).LetterSpacing(0.06f).FontColor(TextoTenue);
                });
            });
        }
    }
}
