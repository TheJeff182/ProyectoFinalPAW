using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ProyectoFinalPAW.Core.Entities;
using ProyectoFinalPAW.Core.Export;
using ProyectoFinalPAW.Core.Interfaces;
using ProyectoFinalPAW.Infrastructure.Services;
using ProyectoFinalPAW.Web.Models;
using ProyectoFinalPAW.Web.Services;

namespace ProyectoFinalPAW.Web.Pages;

// Los favoritos se muestran únicamente para el usuario actual; las operaciones protegidas
// validan explícitamente la sesión en cada handler.
public class FavoritosModel(
    IFavoriteRepository favorites,
    DashboardAggregator aggregator,
    ICurrentUser currentUser,
    IConfiguration config) : PageModel
{
    // Tarjetas de los favoritos del usuario actual.
    public List<MediaCardModel> Cards { get; private set; } = [];

    // Indica si hay un usuario con sesión (o el usuario de prueba en desarrollo).
    public bool IsLoggedIn { get; private set; }

    // Se cargan únicamente los favoritos del usuario actual (el id sale de la sesión, no de la dirección ni del navegador).
    public async Task OnGetAsync(CancellationToken ct)
    {
        var userId = currentUser.UserId;
        IsLoggedIn = userId is not null;

        if (userId is null)
            return;

        var list = await favorites.GetByUserAsync(userId, ct);

        // Todos son favoritos, por eso cada tarjeta se muestra con el corazón lleno.
        Cards = list
            .Where(f => f.ContentItem is not null)
            .Select(f => new MediaCardModel(
                f.ContentItem!.ToExportItem(),
                f.ContentItem.SourceId,
                IsFavorite: true,
                CanFavorite: true))
            .ToList();
    }

    // Se exportan los favoritos del usuario actual como archivo JSON descargable (formato estándar 1.0).
    public async Task<IActionResult> OnGetExportAsync(CancellationToken ct)
    {
        var userId = currentUser.UserId;
        if (userId is null)
            return Unauthorized();

        var list = await favorites.GetByUserAsync(userId, ct);
        var contents = list.Where(f => f.ContentItem is not null).Select(f => f.ContentItem!).ToList();

        // Sin favoritos no hay nada que exportar.
        if (contents.Count == 0)
            return RedirectToPage();

        // Los favoritos se agrupan por fuente, como en el archivo del dashboard.
        var export = new DashboardExport
        {
            ExportedAt = DateTime.UtcNow,
            ExportedBy = config["Dashboard:GroupName"] ?? "ProyectoFinalPAW",
            Sources = contents
                .GroupBy(c => c.SourceId)
                .Select(g => new ExportSource
                {
                    Id = g.Key,
                    Name = g.First().Source?.Name ?? g.Key,
                    Url = g.First().Source?.Url,
                    Category = g.First().Source?.Category,
                    Items = g.Select(c => c.ToExportItem()).ToList()
                })
                .ToList()
        };

        var fileName = $"mediahub-favoritos-{DateTime.UtcNow:yyyyMMdd-HHmm}.json";
        return File(Encoding.UTF8.GetBytes(export.ToJson()), "application/json", fileName);
    }

    // Se marca o se quita un favorito desde cualquier tarjeta. Si ya era favorito se quita, y si no, se marca.
    public async Task<IActionResult> OnPostToggleAsync(string sourceId, string itemId, string? returnUrl, CancellationToken ct)
    {
        // El usuario sale de la sesión en el servidor, nunca de datos enviados por el navegador.
        var userId = currentUser.UserId;
        if (userId is null)
            return Unauthorized();

        var keys = await favorites.GetKeysAsync(userId, ct);

        if (keys.Contains($"{sourceId}|{itemId}"))
        {
            await favorites.RemoveAsync(userId, sourceId, itemId, ct);
        }
        else
        {
            // Si el contenido ya está en la base de datos (por ejemplo, uno importado), se marca desde ahí.
            var saved = await favorites.AddStoredAsync(userId, sourceId, itemId, ct);

            if (!saved)
            {
                // Si no, viene del dashboard: el item se busca en el servidor para no confiar en lo que envíe el navegador.
                // Solo se consulta la fuente de ese item, no todo el dashboard.
                var source = await aggregator.GetSourceAsync(sourceId, ct);
                var item = source?.Items.FirstOrDefault(i => i.Id == itemId);

                if (source is null || item is null)
                    return NotFound();

                await favorites.AddAsync(userId, source, item, ct);
            }
        }

        // Solo se redirige a direcciones de esta misma aplicación.
        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : "/");
    }
}
