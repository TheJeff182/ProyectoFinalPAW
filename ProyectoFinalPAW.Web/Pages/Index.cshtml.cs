using Microsoft.AspNetCore.Mvc;
using System.Text;
using ProyectoFinalPAW.Core.Export;
using ProyectoFinalPAW.Core.Interfaces;
using ProyectoFinalPAW.Infrastructure.Services;
using ProyectoFinalPAW.Web.Models;
using ProyectoFinalPAW.Web.Services;

namespace ProyectoFinalPAW.Web.Pages;

public class IndexModel(DashboardAggregator aggregator, IFavoriteRepository favorites, ICurrentUser currentUser)
    : CardPageModel(favorites, currentUser)
{
    // Se guarda el contenido que es mostrado en el dashboard.
    public DashboardExport Dashboard { get; private set; } = new();

    // El contenido de todas las fuentes y los favoritos del usuario son cargados al abrir la página.
    public async Task OnGetAsync(CancellationToken ct)
    {
        Dashboard = await aggregator.BuildAsync(ct);
        await LoadFavoritesAsync(ct);
    }

    // Se consulta el contenido actual del dashboard, se convierte a UTF-8 y se entrega como archivo JSON descargable.
    public async Task<IActionResult> OnGetExportAsync(CancellationToken ct)
    {
        var export = await aggregator.BuildAsync(ct);
        var json = export.ToJson();
        var fileName = $"mediahub-{DateTime.UtcNow:yyyyMMdd-HHmm}.json";

        return File(Encoding.UTF8.GetBytes(json), "application/json", fileName);
    }
}
