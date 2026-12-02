using ProyectoFinalPAW.Core.Entities;
using ProyectoFinalPAW.Core.Export;

namespace ProyectoFinalPAW.Core.Interfaces;

// Se define el contrato para manejar los favoritos de cada usuario.
// Todos los métodos reciben el userId y solo trabajan con los favoritos de ese usuario.
public interface IFavoriteRepository
{
    // Se marca como favorito un item que viene del dashboard. Si ya era favorito no pasa nada (no se duplica).
    Task AddAsync(string userId, ExportSource source, ExportItem item, CancellationToken ct = default);

    // Se marca como favorito un contenido que ya está guardado en la base de datos (por ejemplo, uno importado).
    // Devuelve false si ese contenido no existe en la base de datos.
    Task<bool> AddStoredAsync(string userId, string sourceId, string itemId, CancellationToken ct = default);

    // Se quita un item de los favoritos del usuario (IsFavorite pasa a false).
    Task RemoveAsync(string userId, string sourceId, string itemId, CancellationToken ct = default);

    // Se obtienen solo los favoritos del usuario, con su contenido y su fuente, del más reciente al más antiguo.
    Task<List<FavoriteItem>> GetByUserAsync(string userId, CancellationToken ct = default);

    // Se obtienen las llaves ("sourceId|itemId") de los favoritos del usuario, para pintar el corazón en las tarjetas.
    Task<HashSet<string>> GetKeysAsync(string userId, CancellationToken ct = default);
}
