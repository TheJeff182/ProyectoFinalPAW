using ProyectoFinalPAW.Core.Export;
using ProyectoFinalPAW.Core.Interfaces;
using ProyectoFinalPAW.Infrastructure.Services;
using ProyectoFinalPAW.Web.Models;
using ProyectoFinalPAW.Web.Services;

namespace ProyectoFinalPAW.Web.Pages;

public class SpaceflightNewsModel(DashboardAggregator aggregator, IFavoriteRepository favorites, ICurrentUser currentUser)
    : CardPageModel(favorites, currentUser)
{
    // Se guarda únicamente la fuente Spaceflight News que será mostrada en la vista.
    public ExportSource Source { get; private set; } = new()
    {
        Id = "spaceflight-news",
        Name = "Spaceflight News",
        Category = Categories.Ciencia
    };

    // El dashboard es cargado, se selecciona solo la fuente Spaceflight News y se cargan los favoritos del usuario.
    public async Task OnGetAsync(CancellationToken ct)
    {
        var dashboard = await aggregator.BuildAsync(ct);
        Source = dashboard.Sources.FirstOrDefault(s => s.Id == "spaceflight-news") ?? Source;
        await LoadFavoritesAsync(ct);
    }
}
