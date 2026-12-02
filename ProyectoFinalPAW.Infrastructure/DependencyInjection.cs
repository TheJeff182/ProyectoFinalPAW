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
        // Se registra el agregador del dashboard.
        services.AddScoped<DashboardAggregator>();

        return services;
    }
}
