using Microsoft.EntityFrameworkCore;
using SigesTI.Web.Models;

namespace SigesTI.Web.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<UsuarioSistema> UsuariosSistema { get; set; }
        public DbSet<BitacoraUsuario> BitacoraUsuarios { get; set; }
        public DbSet<PermisoRol> PermisosRol { get; set; }
        public DbSet<Solicitud> Solicitudes { get; set; }
        public DbSet<Notificacion> Notificaciones { get; set; }
        public DbSet<Aviso> Avisos { get; set; }
        public DbSet<Ticket> Tickets { get; set; }
        public DbSet<SistemaTicket> SistemasTicket { get; set; }
        public DbSet<CategoriaTicket> CategoriasTicket { get; set; }
        public DbSet<SubcategoriaTicket> SubcategoriasTicket { get; set; }
        public DbSet<SigesTI.Web.Models.Personal> Personal { get; set; }
        public DbSet<Cliente> Clientes { get; set; }
        public DbSet<ContactoCliente> ContactosCliente { get; set; }
        public DbSet<TareaProgramada> TareasProgramadas { get; set; }
        public DbSet<TipoTareaProgramada> TiposTareaProgramada { get; set; }

        public DbSet<EquipoRespaldo> EquiposRespaldo { get; set; }
        public DbSet<ProgramacionRespaldo> ProgramacionRespaldos { get; set; }

        public DbSet<CampanaRenovacion> CampanaRenovacion { get; set; }
        public DbSet<CampanaRenovacionDetalle> CampanaRenovacionDetalle { get; set; }

        public DbSet<GraficaPersonalizada> GraficasPersonalizadas { get; set; }


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // 1. Mapeo de la tabla Personal
            modelBuilder.Entity<SigesTI.Web.Models.Personal>().ToTable("Personal");

            // 2. Clave primaria de Personal es 'Id' tal como lo tienes declarado
            modelBuilder.Entity<SigesTI.Web.Models.Personal>().HasKey(p => p.Id);

            // 3. Mapeo de la tabla Solicitudes
            modelBuilder.Entity<Solicitud>().ToTable("Solicitudes");

            // 4. Relación corregida definitiva:
            // Conecta IdPersonal de la Solicitud con el Id del Personal
            modelBuilder.Entity<Solicitud>()
                .HasOne(s => s.Personal)
                .WithMany()
                .HasForeignKey(s => s.IdPersonal)
                .HasPrincipalKey(p => p.Id);
        }
    }
}