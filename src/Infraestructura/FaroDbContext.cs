using Dominio;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Infraestructura;

public class FaroDbContext(DbContextOptions<FaroDbContext> opciones) : DbContext(opciones)
{
    public DbSet<Campana> Campanas => Set<Campana>();
    public DbSet<Prospecto> Prospectos => Set<Prospecto>();

    protected override void ConfigureConventions(ModelConfigurationBuilder convenciones)
    {
        convenciones.Properties<DateTime>().HaveConversion<FechaUtc>().HaveColumnType("datetime2(3)");

        // EF crea un índice por cada clave foránea; aquí ninguna consulta lo usa y encarece cada registro.
        convenciones.Conventions.Remove(typeof(ForeignKeyIndexConvention));
    }

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        modelo.Entity<Campana>(campana =>
        {
            campana.ToTable("Campana");
            campana.Property(c => c.Codigo).HasMaxLength(30).IsUnicode(false);
            campana.Property(c => c.AnuncianteCodigo).HasMaxLength(50).IsUnicode(false);
            campana.Property(c => c.Nombre).HasMaxLength(120);
            campana.Property(c => c.Canal).HasMaxLength(120);
            campana.HasIndex(c => c.Codigo).IsUnique().HasDatabaseName("UX_Campana_Codigo");
        });

        modelo.Entity<Prospecto>(prospecto =>
        {
            prospecto.ToTable("Prospecto");
            prospecto.Property(p => p.AnuncianteCodigo).HasMaxLength(50).IsUnicode(false);
            prospecto.Property(p => p.CorreoNormalizado).HasMaxLength(120).UseCollation("Latin1_General_100_BIN2");
            prospecto.Property(p => p.Nombre).HasMaxLength(80);
            prospecto.Property(p => p.Celular).HasMaxLength(10).IsUnicode(false).IsFixedLength();
            prospecto.Property(p => p.VersionPolitica).HasMaxLength(30).IsUnicode(false);

            // Una persona por anunciante, aunque llegue por varias campañas.
            prospecto.HasIndex(p => new { p.AnuncianteCodigo, p.CorreoNormalizado })
                .IsUnique().HasDatabaseName("UX_Prospecto_Anunciante_Correo");

            // Entrega el listado ya ordenado y con todas sus columnas.
            prospecto.HasIndex(p => new { p.CampanaOrigenId, p.FechaRegistro, p.Id })
                .IsDescending(false, true, true)
                .IncludeProperties(p => new { p.Nombre, p.CorreoNormalizado, p.Celular, p.Interacciones })
                .HasDatabaseName("IX_Prospecto_Listado");

            // Impide que el anunciante copiado difiera del de la campaña.
            prospecto.HasOne<Campana>().WithMany()
                .HasForeignKey(p => new { p.CampanaOrigenId, p.AnuncianteCodigo })
                .HasPrincipalKey(c => new { c.Id, c.AnuncianteCodigo })
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private class FechaUtc() : ValueConverter<DateTime, DateTime>(
        fecha => fecha, fecha => DateTime.SpecifyKind(fecha, DateTimeKind.Utc));
}
