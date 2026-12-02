
using System.Text.Json;
using Microsoft.Extensions.Logging;
using ProyectoFinalPAW.Core.Export;
using ProyectoFinalPAW.Core.Interfaces;

namespace ProyectoFinalPAW.Infrastructure.Providers;

// Los animes de Kitsu son consumidos y traducidos al formato estándar.
public class KitsuProvider(
    HttpClient http,
    ILogger<KitsuProvider> logger) : IContentProvider
{
    private const string Endpoint =
        "https://kitsu.io/api/edge/anime?page%5Blimit%5D=12";

    public string SourceId => "kitsu";

    public async Task<ExportSource> GetContentAsync(
        int limit = 12,
        CancellationToken ct = default)
    {
        // Se crea la fuente con sus datos fijos.
        var source = new ExportSource
        {
            Id = SourceId,
            Name = "Kitsu",
            Url = Endpoint,
            Category = Categories.Entretenimiento
        };

        try
        {
            // La respuesta de la API es descargada y leída como JSON.
            await using var stream =
                await http.GetStreamAsync(Endpoint, ct);

            using var doc = await JsonDocument.ParseAsync(
                stream, cancellationToken: ct);

            // Los animes se encuentran dentro de la propiedad "data".
            var animes = doc.RootElement.GetProperty("data");

            // Cada anime es traducido a un ExportItem.
            foreach (var anime in animes.EnumerateArray().Take(limit))
            {
                // Se obtiene el identificador del anime.
                var id = anime.GetProperty("id").GetString();

                // Los datos principales se encuentran en "attributes".
                var attributes = anime.GetProperty("attributes");

                // Se obtiene el título principal del anime.
                var title = attributes.GetProperty("canonicalTitle")
                    .GetString() ?? "Anime";

                // Se obtiene la imagen del anime si está disponible.
                string? thumbnail = null;

                if (attributes.TryGetProperty("posterImage", out var poster)
                    && poster.ValueKind == JsonValueKind.Object
                    && poster.TryGetProperty("medium", out var image)
                    && image.ValueKind == JsonValueKind.String)
                {
                    thumbnail = image.GetString();
                }

                // Se obtiene la fecha de estreno si está disponible.
                var createdAt = DateTime.UtcNow;

                if (attributes.TryGetProperty("startDate", out var startDate)
                    && startDate.ValueKind == JsonValueKind.String)
                {
                    if (DateTime.TryParse(
                        startDate.GetString(), out var date))
                    {
                        createdAt = DateTime.SpecifyKind(
                            date, DateTimeKind.Utc);
                    }
                }

                // Se obtiene la descripción si está disponible.
                string? description = null;

                if (attributes.TryGetProperty("synopsis", out var synopsis)
                    && synopsis.ValueKind == JsonValueKind.String)
                {
                    description = synopsis.GetString();
                }

                // Se construye el enlace del anime en Kitsu.
                var url = $"https://kitsu.app/anime/{id}";

                // Se agrega el anime al formato estándar del proyecto.
                // El objeto JSON original se conserva dentro de "Data".
                source.Items.Add(new ExportItem
                {
                    Id = $"{SourceId}-{id}",
                    Title = title,
                    MediaType = MediaTypes.Image,
                    CreatedAt = createdAt,
                    Category = Categories.Entretenimiento,
                    Url = url,
                    Thumbnail = thumbnail,
                    Description = description,
                    Data = anime.Clone()
                });
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // El error es registrado y se devuelve la fuente vacía
            // para no interrumpir el funcionamiento del dashboard.
            logger.LogWarning(ex, "Falló la fuente {Source}", SourceId);
        }

        return source;
    }
}
