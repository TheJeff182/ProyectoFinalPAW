using ProyectoFinalPAW.Core.Entities;
using ProyectoFinalPAW.Core.Export;

namespace ProyectoFinalPAW.Core.Interfaces;

// Se informa cuántos items se insertaron y cuántos se actualizaron al guardar una fuente.
public record UpsertResult(int Inserted, int Updated);

// Se define el contrato para guardar contenido en la base de datos sin generar duplicados (upsert).
// Lo usan la importación de JSON y los favoritos.
public interface IContentRepository
{
    // Se guarda una fuente con todos sus items (es la importación de un JSON).
    // Cada item queda marcado como importado (IsImported = true).
    // Si el item ya existe (mismo SourceId e ItemId), se actualiza la misma fila.
    // Todo se guarda en una sola operación: si algo falla, no se guarda nada.
    Task<UpsertResult> UpsertSourceAsync(ExportSource source, CancellationToken ct = default);

    // Se guarda un solo item (y su fuente si no existe). Se usa al marcar un favorito del dashboard.
    // No cambia el valor de IsImported: un item importado sigue siendo importado.
    // Devuelve el item guardado, con su Id de la base de datos.
    Task<ContentItem> UpsertItemAsync(ExportSource source, ExportItem item, CancellationToken ct = default);

    // Se obtienen los items importados (IsImported = true), con su fuente, del más reciente al más antiguo.
    Task<List<ContentItem>> GetImportedAsync(CancellationToken ct = default);
}
