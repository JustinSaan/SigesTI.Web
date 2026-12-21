using System.Text;
using System.Text.Json;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace SigesTI.Web.Pages.Shared
{
    // pasa al PDF lo que se escribe en el editor con formato (js/Actividades/puntos-relevantes.js):
    // negritas, cursiva, subrayado, viñetas y listas numeradas
    public static class TextoConFormatoPdf
    {
        private const int NivelMaximo = 8;

        private record Tramo(string Texto, bool Negritas, bool Cursiva, bool Subrayado);

        private class Renglon
        {
            public List<Tramo> Tramos { get; } = new();
            public string? Lista { get; set; }
            public int Nivel { get; set; }
        }

        public static void Dibujar(IContainer contenedor, string? contenido, string textoVacio, float tamano, float interlineado)
        {
            var renglones = Leer(contenido);

            contenedor
                .DefaultTextStyle(e => e.FontSize(tamano).LineHeight(interlineado))
                .Column(columna =>
                {
                    if (renglones.Count == 0)
                    {
                        columna.Item().Text(textoVacio);
                        return;
                    }

                    var contadores = new int[NivelMaximo + 1];

                    foreach (var renglon in renglones)
                    {
                        // un parrafo reinicia la numeracion; un punto solo la de los niveles de adentro
                        int desde = renglon.Lista == null ? 0 : renglon.Nivel + 1;
                        Array.Clear(contadores, desde, contadores.Length - desde);

                        // mismas sangrias que la vista previa
                        var item = columna.Item().PaddingLeft(tamano * 3 * renglon.Nivel);

                        if (renglon.Lista == null)
                        {
                            item.Text(t => Escribir(t, renglon));
                            continue;
                        }

                        string marca = renglon.Lista == "ordered"
                            ? Numero(++contadores[renglon.Nivel], renglon.Nivel) + "."
                            : "•";

                        item.Row(fila =>
                        {
                            fila.ConstantItem(tamano * 2.7f).AlignRight().Text(marca);
                            fila.ConstantItem(tamano * 0.3f);
                            fila.RelativeItem().Text(t => Escribir(t, renglon));
                        });
                    }
                });
        }

        private static void Escribir(TextDescriptor texto, Renglon renglon)
        {
            // un renglon vacio tambien ocupa su lugar
            if (renglon.Tramos.Count == 0) texto.Span(" ");

            foreach (var tramo in renglon.Tramos)
            {
                var span = texto.Span(tramo.Texto);
                if (tramo.Negritas) span.Bold();
                if (tramo.Cursiva) span.Italic();
                if (tramo.Subrayado) span.Underline();
            }
        }

        private static List<Renglon> Leer(string? contenido)
        {
            if (string.IsNullOrWhiteSpace(contenido)) return new List<Renglon>();

            List<Renglon> renglones;
            try
            {
                using var json = JsonDocument.Parse(contenido);
                renglones = LeerDelta(json.RootElement);
            }
            catch (Exception ex) when (ex is JsonException or InvalidOperationException or KeyNotFoundException)
            {
                // si no viene del editor se imprime como texto simple
                renglones = contenido.Trim().ReplaceLineEndings("\n").Split('\n')
                    .Select(linea =>
                    {
                        var renglon = new Renglon();
                        if (linea != "") renglon.Tramos.Add(new Tramo(linea, false, false, false));
                        return renglon;
                    })
                    .ToList();
            }

            // sin renglones vacios al inicio ni al final
            static bool EstaVacio(Renglon r) => r.Lista == null && r.Tramos.All(t => string.IsNullOrWhiteSpace(t.Texto));
            while (renglones.Count > 0 && EstaVacio(renglones[0])) renglones.RemoveAt(0);
            while (renglones.Count > 0 && EstaVacio(renglones[^1])) renglones.RemoveAt(renglones.Count - 1);
            return renglones;
        }

        // en el Delta de Quill el formato de lista viene en el salto de linea que cierra el renglon
        private static List<Renglon> LeerDelta(JsonElement delta)
        {
            var renglones = new List<Renglon>();
            var actual = new Renglon();

            foreach (var op in delta.GetProperty("ops").EnumerateArray())
            {
                var insertado = op.GetProperty("insert");
                if (insertado.ValueKind != JsonValueKind.String) continue;

                op.TryGetProperty("attributes", out var atributos);
                string[] partes = insertado.GetString()!.Split('\n');

                for (int i = 0; i < partes.Length; i++)
                {
                    if (partes[i] != "")
                        actual.Tramos.Add(new Tramo(partes[i], Activo(atributos, "bold"), Activo(atributos, "italic"), Activo(atributos, "underline")));

                    if (i == partes.Length - 1) break;

                    if (Atributo(atributos, "list") is { ValueKind: JsonValueKind.String } lista)
                        actual.Lista = lista.GetString();
                    if (Atributo(atributos, "indent") is { ValueKind: JsonValueKind.Number } nivel && nivel.TryGetInt32(out int valor))
                        actual.Nivel = Math.Clamp(valor, 0, NivelMaximo);

                    renglones.Add(actual);
                    actual = new Renglon();
                }
            }

            if (actual.Tramos.Count > 0) renglones.Add(actual);
            return renglones;
        }

        private static JsonElement? Atributo(JsonElement atributos, string nombre) =>
            atributos.ValueKind == JsonValueKind.Object && atributos.TryGetProperty(nombre, out var valor) ? valor : null;

        private static bool Activo(JsonElement atributos, string nombre) =>
            Atributo(atributos, nombre)?.ValueKind == JsonValueKind.True;

        // 1, 2, 3 en el primer nivel; a, b, c en el segundo; i, ii, iii en el tercero
        private static string Numero(int numero, int nivel)
        {
            if (nivel % 3 == 0) return numero.ToString();

            var resultado = new StringBuilder();
            if (nivel % 3 == 1)
            {
                for (; numero > 0; numero = (numero - 1) / 26)
                    resultado.Insert(0, (char)('a' + (numero - 1) % 26));
                return resultado.ToString();
            }

            (int Valor, string Letra)[] romanos =
                { (100, "c"), (90, "xc"), (50, "l"), (40, "xl"), (10, "x"), (9, "ix"), (5, "v"), (4, "iv"), (1, "i") };
            foreach (var (valor, letra) in romanos)
                for (; numero >= valor; numero -= valor) resultado.Append(letra);
            return resultado.ToString();
        }
    }
}
