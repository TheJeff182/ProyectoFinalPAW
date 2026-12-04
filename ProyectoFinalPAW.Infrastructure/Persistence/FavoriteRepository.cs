using Microsoft.EntityFrameworkCore;
using ProyectoFinalPAW.Core.Entities;
using ProyectoFinalPAW.Core.Export;
using ProyectoFinalPAW.Core.Interfaces;

namespace ProyectoFinalPAW.Infrastructure.Persistence;

// Se guardan y consultan los favoritos en la tabla Favorites.
public class FavoriteRepository(AppDbContext db, IContentRepository content) : IFavoriteRepository
{
    public async Task AddAsync(string userId, ExportSource source, ExportItem item, CancellationToken ct = default)
    {
        await RunWithRetryAsync(async () =>
        {
            // Se guarda el contenido (sin duplicar) y después se crea o se reactiva el favorito.
            var contentItem = await content.UpsertItemAsync(source, item, ct);
            await EnsureFavoriteAsync(userId, contentItem.Id, ct);
        });
    }

    public async Task<bool> AddStoredAsync(string userId, string sourceId, string itemId, CancellationToken ct = default)
    {
        // Se busca el contenido que ya está en la base de datos.
        var contentId = await db.ContentItems
            .AsNoTracking()
            .Where(i => i.SourceId == sourceId && i.ItemId == itemId)
            .Select(i => (int?)i.Id)
            .FirstOrDefaultAsync(ct);

        if (contentId is null)
            return false;

        await RunWithRetryAsync(() => EnsureFavoriteAsync(userId, contentId.Value, ct));
        return true;
    }

    public async Task RemoveAsync(string userId, string sourceId, string itemId, CancellationToken ct = default)
    {
        // Solo se busca entre los favoritos de este usuario.
        var favorite = await db.Favorites.FirstOrDefaultAsync(f =>
            f.UserId == userId
            && f.IsFavorite
            && f.ContentItem!.SourceId == sourceId
            && f.ContentItem.ItemId == itemId, ct);

        if (favorite is null)
            return;

        // La fila no se borra: IsFavorite pasa a false.
        favorite.IsFavorite = false;
        favorite.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
    }

    public async Task<List<FavoriteItem>> GetByUserAsync(string userId, CancellationToken ct = default)
    {
        // El filtro por usuario evita que alguien vea los favoritos de otro.
        return await db.Favorites
            .AsNoTracking()
            .Include(f => f.ContentItem)
                .ThenInclude(c => c!.Source)
            .Where(f => f.UserId == userId && f.IsFavorite)
            .OrderByDescending(f => f.UpdatedAt)
            .ToListAsync(ct);
    }

    public async Task<HashSet<string>> GetKeysAsync(string userId, CancellationToken ct = default)
    {
        var keys = await db.Favorites
            .AsNoTracking()
            .Where(f => f.UserId == userId && f.IsFavorite)
            .Select(f => new { f.ContentItem!.SourceId, f.ContentItem.ItemId })
            .ToListAsync(ct);

        return keys.Select(k => $"{k.SourceId}|{k.ItemId}").ToHashSet();
    }

    // Se crea el favorito del usuario o, si ya existía pero estaba quitado, se vuelve a activar.
    private async Task EnsureFavoriteAsync(string userId, int contentItemId, CancellationToken ct)
    {
        var favorite = await db.Favorites
            .FirstOrDefaultAsync(f => f.UserId == userId && f.ContentItemId == contentItemId, ct);

        if (favorite is null)
        {
            db.Favorites.Add(new FavoriteItem { UserId = userId, ContentItemId = contentItemId });
        }
        else if (!favorite.IsFavorite)
        {
            favorite.IsFavorite = true;
            favorite.UpdatedAt = DateTime.UtcNow;
        }

        await db.SaveChangesAsync(ct);
    }

    // Si dos peticiones llegan al mismo tiempo (doble clic), la otra ya creó la fila.
    // Se limpia el estado y se reintenta una vez.
    private async Task RunWithRetryAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            await action();
        }
    }
}
