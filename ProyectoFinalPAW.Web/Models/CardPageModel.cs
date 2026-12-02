using Microsoft.AspNetCore.Mvc.RazorPages;
using ProyectoFinalPAW.Core.Export;
using ProyectoFinalPAW.Core.Interfaces;
using ProyectoFinalPAW.Web.Services;

namespace ProyectoFinalPAW.Web.Models;

// Se comparte entre las páginas que muestran tarjetas: carga los favoritos del usuario y arma el modelo de cada tarjeta.
public abstract class CardPageModel(IFavoriteRepository favorites, ICurrentUser currentUser) : PageModel
{
    // Llaves ("sourceId|itemId") de los favoritos del usuario actual.
    private HashSet<string> _favoriteKeys = [];

    // Indica si hay un usuario que pueda marcar favoritos.
    public bool CanFavorite => currentUser.UserId is not null;

    // Se cargan los favoritos del usuario actual (si no hay usuario, no se carga nada).
    protected async Task LoadFavoritesAsync(CancellationToken ct)
    {
        var userId = currentUser.UserId;
        if (userId is not null)
            _favoriteKeys = await favorites.GetKeysAsync(userId, ct);
    }

    // Se arma el modelo de una tarjeta para pasarlo al partial _MediaCard.
    public MediaCardModel Card(string sourceId, ExportItem item)
        => new(item, sourceId, _favoriteKeys.Contains($"{sourceId}|{item.Id}"), CanFavorite);
}
