using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProyectoFinalPAW.Core.Entities;
using ProyectoFinalPAW.Core.Interfaces;
using ProyectoFinalPAW.Infrastructure.Services;

namespace ProyectoFinalPAW.Infrastructure.Persistence;

// Se registra la base de datos en un archivo aparte para no modificar AddInfrastructure() del resto del equipo.
public static class PersistenceServiceExtensions
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, string connectionString)
    {
        // El AppDbContext es registrado con SQLite (una instancia por petición web).
        services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));

        // Se registran los repositorios: contenido (sin duplicados) y favoritos.
        services.AddScoped<IContentRepository, ContentRepository>();
        services.AddScoped<IFavoriteRepository, FavoriteRepository>();

        // Se registra el servicio de importación, que necesita el repositorio de contenido.
        services.AddScoped<ImportService>();

        // Se registran los servicios del login: usuarios, cifrado de contraseñas, validación y usuarios predefinidos.
        services.AddScoped<IUsuarioRepository, UsuarioRepository>();
        services.AddScoped<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
        services.AddScoped<AuthService>();
        services.AddScoped<UsuarioSeeder>();

        return services;
    }
}
