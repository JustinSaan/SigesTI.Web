using System.Globalization;
using System.Text;

namespace SigesTI.Web.Models
{
    /*
     * Firma vectorial: el navegador manda los trazos del recuadro de 600x240
     * como "x,y x,y;x,y x,y" (cada ";" separa un trazo) y aquí se arma el SVG.
     * Se arma solo con números, así que no se le puede meter código.
     */
    public static class FirmaSvg
    {
        private const double Ancho = 600, Alto = 240, Margen = 6;

        public static string? Crear(string? trazos)
        {
            if (string.IsNullOrWhiteSpace(trazos) || trazos.Length > 200_000) return null;

            var lineas = new List<List<(double X, double Y)>>();

            foreach (var trazo in trazos.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var puntos = new List<(double X, double Y)>();

                foreach (var par in trazo.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                {
                    var xy = par.Split(',');
                    if (xy.Length != 2 || !Numero(xy[0], out double x) || !Numero(xy[1], out double y)) return null;

                    puntos.Add((Math.Clamp(x, 0, Ancho), Math.Clamp(y, 0, Alto)));
                }

                if (puntos.Count > 1) lineas.Add(puntos);
            }

            if (lineas.Count == 0) return null;

            // el svg se recorta a lo que ocupa la firma para que se vea grande sobre la linea
            var todos = lineas.SelectMany(l => l).ToList();
            double minX = todos.Min(p => p.X) - Margen, minY = todos.Min(p => p.Y) - Margen;
            double ancho = todos.Max(p => p.X) - minX + Margen, alto = todos.Max(p => p.Y) - minY + Margen;

            // curvas suaves: cada curva termina a la mitad entre un punto y el siguiente
            var ruta = new StringBuilder();
            foreach (var p in lineas)
            {
                ruta.Append($"M{T(p[0].X)} {T(p[0].Y)}");
                for (int i = 1; i < p.Count - 1; i++)
                {
                    ruta.Append($"Q{T(p[i].X)} {T(p[i].Y)} {T((p[i].X + p[i + 1].X) / 2)} {T((p[i].Y + p[i + 1].Y) / 2)}");
                }
                ruta.Append($"L{T(p[^1].X)} {T(p[^1].Y)}");
            }

            return $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"{T(minX)} {T(minY)} {T(ancho)} {T(alto)}\">" +
                   $"<path d=\"{ruta}\" fill=\"none\" stroke=\"#0f172a\" stroke-width=\"3\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/></svg>";
        }

        public static bool EsSvg(string firma) => firma.StartsWith("<svg");

        // para <img src>; las firmas guardadas antes como png siguen funcionando
        public static string Src(string firma)
        {
            return EsSvg(firma)
                ? "data:image/svg+xml;base64," + Convert.ToBase64String(Encoding.UTF8.GetBytes(firma))
                : "data:image/png;base64," + firma;
        }

        private static bool Numero(string texto, out double valor)
        {
            return double.TryParse(texto, NumberStyles.Float, CultureInfo.InvariantCulture, out valor) && double.IsFinite(valor);
        }

        private static string T(double valor) => valor.ToString("0.#", CultureInfo.InvariantCulture);
    }
}
