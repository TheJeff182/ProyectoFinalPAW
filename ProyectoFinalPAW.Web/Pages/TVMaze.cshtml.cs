using ProyectoFinalPAW.Core.Export;
using ProyectoFinalPAW.Core.Interfaces;
using ProyectoFinalPAW.Infrastructure.Services;
using ProyectoFinalPAW.Web.Models;
using ProyectoFinalPAW.Web.Services;

namespace ProyectoFinalPAW.Web.Pages;

public class TVMazeModel(DashboardAggregator aggregator, IFavoriteRepository favorites, ICurrentUser currentUser)
    : CardPageModel(favorites, currentUser)
{
    // Se guarda únicamente la fuente TVMaze que será mostrada en la vista.
    public ExportSource Source { get; private set; } = new()
    {
        Id = "tvmaze",
        Name = "TVMaze",
        Category = Categories.Entretenimiento
    };

    // El dashboard es cargado, se selecciona solo la fuente TVMaze y se cargan los favoritos del usuario.
    public async Task OnGetAsync(CancellationToken ct)
    {
        var dashboard = await aggregator.BuildAsync(ct);
        Source = dashboard.Sources.FirstOrDefault(s => s.Id == "tvmaze") ?? Source;
        await LoadFavoritesAsync(ct);
    }
}
