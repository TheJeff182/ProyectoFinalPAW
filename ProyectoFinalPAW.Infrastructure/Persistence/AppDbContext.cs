using Microsoft.EntityFrameworkCore;
using ProyectoFinalPAW.Core.Entities;

namespace ProyectoFinalPAW.Infrastructure.Persistence;

// Se define la base de datos de la aplicación: una clase por tabla (DbSet) y sus reglas.
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    // Cada DbSet es una tabla de la base de datos.
    public DbSet<ContentSource> ContentSources => Set<ContentSource>();
    public DbSet<ContentItem> ContentItems => Set<ContentItem>();
    public DbSet<FavoriteItem> Favorites => Set<FavoriteItem>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Tabla ContentSources: la clave primaria es el source.id del estándar.
        modelBuilder.Entity<ContentSource>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).IsRequired();
        });

        // Tabla ContentItems: la pareja (SourceId, ItemId) no se puede repetir, lo que evita duplicados al importar.
        modelBuilder.Entity<ContentItem>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.SourceId).IsRequired();
            e.Property(x => x.ItemId).IsRequired();
            e.Property(x => x.Title).IsRequired();
            e.Property(x => x.MediaType).IsRequired();

            e.HasIndex(x => new { x.SourceId, x.ItemId }).IsUnique();

            e.HasOne(x => x.Source)
             .WithMany(s => s.Items)
             .HasForeignKey(x => x.SourceId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // Tabla Favorites: un usuario no puede tener el mismo contenido dos veces.
        modelBuilder.Entity<FavoriteItem>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.UserId).IsRequired();

            e.HasIndex(x => new { x.UserId, x.ContentItemId }).IsUnique();

            e.HasOne(x => x.ContentItem)
             .WithMany()
             .HasForeignKey(x => x.ContentItemId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // Tabla Usuarios: usuarios predefinidos para el login. El nombre de usuario no se puede repetir.
        modelBuilder.Entity<Usuario>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.NombreUsuario).IsRequired();
            e.Property(x => x.NombreCompleto).IsRequired();
            e.Property(x => x.PasswordHash).IsRequired();

            e.HasIndex(x => x.NombreUsuario).IsUnique();
        });
    }
}
