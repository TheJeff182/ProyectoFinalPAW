using ProyectoFinalPAW.Core.Export;

namespace ProyectoFinalPAW.Core.Entities;

// Se representa un contenido guardado en la base de datos.
// Aquí se guardan los items importados de otros grupos y los items de las APIs que un usuario marca como favoritos.
public class ContentItem
{
    // Clave primaria interna de la base de datos (autoincremental). Los favoritos apuntan a este número.
    public int Id { get; set; }

    // Fuente a la que pertenece el contenido (source.id del estándar).
    public string SourceId { get; set; } = string.Empty;
    public ContentSource? Source { get; set; }

    // Id del item según el estándar (item.id). Es único dentro de su fuente, no en toda la tabla.
    // La pareja (SourceId, ItemId) es única y se usa para el upsert al importar.
    public string ItemId { get; set; } = string.Empty;

    // Campos obligatorios del estándar.
    public string Title { get; set; } = string.Empty;
    public string MediaType { get; set; } = MediaTypes.Text;
    public DateTime CreatedAt { get; set; }

    // Campos opcionales del estándar. La categoría se guarda tal como viene; si es null se usa la de la fuente.
    public string? Category { get; set; }
    public string? Url { get; set; }
    public string? Thumbnail { get; set; }
    public string? Description { get; set; }

    // El objeto "data" original de la API se guarda como texto JSON.
    // Al exportar se convierte de nuevo en objeto (nunca se exporta como string).
    public string? DataJson { get; set; }

    // Campo binario is_imported: true = el contenido llegó al importar un JSON de otros grupos.
    // Se muestra en la vista "Importados". Un item importado también puede ser favorito de un usuario.
    public bool IsImported { get; set; }

    // Fecha (UTC) en que el contenido se guardó o se actualizó por última vez.
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
