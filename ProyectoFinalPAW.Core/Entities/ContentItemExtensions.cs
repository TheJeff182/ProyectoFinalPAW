using System.Text.Json;
using ProyectoFinalPAW.Core.Export;

namespace ProyectoFinalPAW.Core.Entities;

// Se convierte un contenido guardado en la base de datos al formato del estándar JSON 1.0.
public static class ContentItemExtensions
{
    public static ExportItem ToExportItem(this ContentItem content) => new()
    {
        Id = content.ItemId,
        Title = content.Title,
        MediaType = content.MediaType,

        // SQLite no guarda la zona horaria: la fecha se trata como UTC.
        CreatedAt = DateTime.SpecifyKind(content.CreatedAt, DateTimeKind.Utc),

        Category = content.Category,
        Url = content.Url,
        Thumbnail = content.Thumbnail,
        Description = content.Description,

        // El texto JSON guardado se convierte de nuevo en objeto.
        Data = ParseData(content.DataJson)
    };

    private static JsonElement? ParseData(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;

        try
        {
            using var document = JsonDocument.Parse(json);
            return document.RootElement.Clone();
        }
        catch (JsonException)
        {
            // Si el texto guardado no es un JSON válido, el item se muestra sin "data".
            return null;
        }
    }
}
