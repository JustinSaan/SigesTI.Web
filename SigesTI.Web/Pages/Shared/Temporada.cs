using Microsoft.AspNetCore.Html;

namespace SigesTI.Web.Pages.Shared
{
    // tema de temporada segun el mes, los colores y adornos estan en css/temporadas.css
    public static class Temporada
    {
        // fuera de temporada regresa null y la pagina queda con el diseño normal
        private static string? Actual => DateTime.Now.Month switch
        {
            9 => "independencia",
            10 or 11 => "otono",
            12 => "navidad",
            _ => null
        };

        // si va directo en el html, Razor deja data-temporada="" cuando es null y se aplica el tema vacio
        public static HtmlString Atributo => new(Actual is null ? "" : $"data-temporada=\"{Actual}\"");
    }
}
