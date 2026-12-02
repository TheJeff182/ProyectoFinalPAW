using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ProyectoFinalPAW.Core.Entities;
using ProyectoFinalPAW.Core.Export;
using ProyectoFinalPAW.Core.Interfaces;

namespace ProyectoFinalPAW.Infrastructure.Persistence;

// Se guarda el contenido en las tablas ContentSources y ContentItems.
public class ContentRepository(AppDbContext db) : IContentRepository
{
    public async Task<UpsertResult> UpsertSourceAsync(ExportSource source, CancellationToken ct = default)
    {
        // Primero se guarda o actualiza la fuente.
        await UpsertSourceRowAsync(source, ct);

        // Los items ya guardados de esta fuente se cargan de una vez (así no se hace una consulta por item).
        var existing = await db.ContentItems
            .Where(i => i.SourceId == source.Id)
            .ToDictionaryAsync(i => i.ItemId, ct);

        var inserted = 0;
        var updated = 0;

        foreach (var item in source.Items)
        {
            if (existing.TryGetValue(item.Id, out var row))
            {
                // Ya existe: se actualiza la misma fila (no se borra, para no perder los favoritos).
                CopyValues(item, row);
                row.IsImported = true;
                updated++;
            }
            else
            {
                // No existe: se crea una fila nueva marcada como importada.
                row = ToEntity(source.Id, item);
                row.IsImported = true;
                db.ContentItems.Add(row);
                existing[item.Id] = row;
                inserted++;
            }
        }

        // Todos los cambios se guardan juntos en una sola transacción.
        await db.SaveChangesAsync(ct);
        return new UpsertResult(inserted, updated);
    }

    public async Task<ContentItem> UpsertItemAsync(ExportSource source, ExportItem item, CancellationToken ct = default)
    {
        await UpsertSourceRowAsync(source, ct);

        var row = await db.ContentItems
            .FirstOrDefaultAsync(i => i.SourceId == source.Id && i.ItemId == item.Id, ct);

        if (row is null)
        {
            // Fila nueva: IsImported queda en false (viene del dashboard, no de un JSON).
            row = ToEntity(source.Id, item);
            db.ContentItems.Add(row);
        }
        else
        {
            // Fila existente: se actualizan los datos, pero IsImported no se toca.
            CopyValues(item, row);
        }

        await db.SaveChangesAsync(ct);
        return row;
    }

    public async Task<List<ContentItem>> GetImportedAsync(CancellationToken ct = default)
    {
        return await db.ContentItems
            .AsNoTracking()
            .Include(i => i.Source)
            .Where(i => i.IsImported)
            .OrderByDescending(i => i.UpdatedAt)
            .ToListAsync(ct);
    }

    // Se busca la fuente: si existe se actualizan sus datos y si no se crea. No guarda los cambios todavía.
    private async Task UpsertSourceRowAsync(ExportSource source, CancellationToken ct)
    {
        var row = await db.ContentSources.FindAsync([source.Id], ct);

        if (row is null)
        {
            db.ContentSources.Add(new ContentSource
            {
                Id = source.Id,
                Name = source.Name,
                Url = source.Url,
                Category = source.Category
            });
        }
        else
        {
            row.Name = source.Name;
            row.Url = source.Url;
            row.Category = source.Category;
        }
    }

    // Se crea una fila nueva a partir de un item del estándar.
    private static ContentItem ToEntity(string sourceId, ExportItem item)
    {
        var entity = new ContentItem { SourceId = sourceId, ItemId = item.Id };
        CopyValues(item, entity);
        return entity;
    }

    // Se copian los valores del item del estándar a la fila de la base de datos.
    private static void CopyValues(ExportItem from, ContentItem to)
    {
        to.Title = from.Title;
        to.MediaType = from.MediaType;
        to.CreatedAt = from.CreatedAt;
        to.Category = from.Category;
        to.Url = from.Url;
        to.Thumbnail = from.Thumbnail;
        to.Description = from.Description;

        // El "data" es guardado como texto JSON.
        to.DataJson = from.Data is { ValueKind: not JsonValueKind.Undefined } data ? data.GetRawText() : null;

        to.UpdatedAt = DateTime.UtcNow;
    }
}
