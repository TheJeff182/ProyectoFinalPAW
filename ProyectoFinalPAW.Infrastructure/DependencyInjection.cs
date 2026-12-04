using Microsoft.Extensions.DependencyInjection;
using ProyectoFinalPAW.Core.Interfaces;
using ProyectoFinalPAW.Infrastructure.Providers;
using ProyectoFinalPAW.Infrastructure.Services;

namespace ProyectoFinalPAW.Infrastructure;

// Los servicios de Infrastructure son registrados en un solo lugar.
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        // Se registra la caché en memoria.
        services.AddMemoryCache();

        // Se registra un Provider por cada API (una línea por API).
        services.AddHttpClient<IContentProvider, ImgflipProvider>();
        services.AddHttpClient<IContentProvider, TvMazeProvider>();
        services.AddHttpClient<IContentProvider, SpaceflightNewsProvider>();
        services.AddHttpClient<IContentProvider, OpenLibraryProvider>();
        //services.AddHttpClient<IContentProvider, JikanProvider>();
        // Se registra Kitsu como reemplazo de Jikan xq esa API se descontinuo en Octubre 2026
        services.AddHttpClient<IContentProvider, KitsuProvider>();

        // APIs restantes del plan (sección 5). Las que usan key la leen de User Secrets:
        // ApiKeys:Currents, ApiKeys:Giphy, ApiKeys:Nasa y ApiKeys:Pexels.
        // Se limita la espera a 15 segundos para que una API lenta no deje el dashboard cargando.
        static void LimitarEspera(HttpClient client) => client.Timeout = TimeSpan.FromSeconds(15);
        services.AddHttpClient<IContentProvider, CurrentsProvider>(LimitarEspera);
        services.AddHttpClient<IContentProvider, GiphyProvider>(LimitarEspera);
        services.AddHttpClient<IContentProvider, NasaApodProvider>(LimitarEspera);
        // Pexels se reemplazó por Lorem Picsum: Pexels pausó la entrega de API keys nuevas.
        services.AddHttpClient<IContentProvider, PicsumProvider>(LimitarEspera);
        // Art Institute se reemplazó por Cleveland: su servidor bloquea las imágenes fuera de artic.edu.
        services.AddHttpClient<IContentProvider, ClevelandArtProvider>(LimitarEspera);

        // Se registra el agregador del dashboard.
        services.AddScoped<DashboardAggregator>();

        return services;
    }
}
