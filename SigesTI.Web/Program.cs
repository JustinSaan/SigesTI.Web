using Microsoft.EntityFrameworkCore;
using QuestPDF.Infrastructure;
using SigesTI.Web.Data;
using SigesTI.Web.Seguridad;

QuestPDF.Settings.License = LicenseType.Community;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddMemoryCache();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<PermisosService>();
builder.Services.AddScoped<SesionService>();
builder.Services.AddSingleton<SesionesActivas>();
builder.Services.AddScoped<NotificacionesService>();
builder.Services.AddHostedService<RecordatoriosAutorizacion>();

// cada handler pasa por el filtro de permisos
builder.Services.AddRazorPages()
    .AddMvcOptions(options => options.Filters.Add<PermisosFilter>());

builder.Services.AddDistributedMemoryCache();

builder.Services.AddSession(options =>
{
    // la inactividad la revisa SesionService (Sesion:MinutosInactividad); aqui se deja mas tiempo
    // para que la sesion siga existiendo y se pueda avisar que caduco
    options.IdleTimeout = TimeSpan.FromDays(1);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseSession();

// sin una sesion activa solo se puede ver el Login
app.Use(async (context, next) =>
{
    var ruta = context.Request.Path;
    bool esPublico = ruta.StartsWithSegments("/InicioSesion") || Path.HasExtension(ruta.Value);

    if (esPublico)
    {
        await next();
        return;
    }

    // a las peticiones de javascript se les responde 401 en lugar de redirigir
    void MandarAlLogin(string url)
    {
        if (context.Request.Headers.XRequestedWith == "XMLHttpRequest")
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        else
            context.Response.Redirect(url);
    }

    if (context.Session.GetInt32("IdUsuario") == null)
    {
        MandarAlLogin("/InicioSesion/Login");
        return;
    }

    // las consultas automaticas (campana de notificaciones) no cuentan como actividad
    bool esSegundoPlano = context.Request.Headers.ContainsKey("X-Segundo-Plano");
    var sesion = context.RequestServices.GetRequiredService<SesionService>();

    if (sesion.CaducoPorInactividad(context, esSegundoPlano))
    {
        MandarAlLogin("/InicioSesion/Login?caducada=true");
        return;
    }

    // que el usuario siga activo y con el mismo rol
    if (!await sesion.ValidarSesionAsync(context, esSegundoPlano))
    {
        MandarAlLogin("/InicioSesion/Login");
        return;
    }

    await next();
});

app.UseAuthorization();

app.MapStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

app.Run();
