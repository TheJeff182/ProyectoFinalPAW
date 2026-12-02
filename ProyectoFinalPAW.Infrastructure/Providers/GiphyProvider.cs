using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using ProyectoFinalPAW.Core.Export;
using ProyectoFinalPAW.Core.Interfaces;

namespace ProyectoFinalPAW.Infrastructure.Providers;

// Los GIFs en tendencia de Giphy son consumidos y traducidos al formato estándar.
// Requiere la key "ApiKeys:Giphy" (User Secrets).
public class GiphyProvider(HttpClient http, IConfiguration config, ILogger<GiphyProvider> logger) : IContentProvider
{
    // La url que se exporta va sin la API key.
    private const string EndpointBase = "https://api.giphy.com/v1/gifs/trending";

    public string SourceId => "giphy";

    public async Task<ExportSource> GetContentAsync(int limit = 12, CancellationToken ct = default)
    {
        // Se crea la fuente con sus datos fijos.
        var source = new ExportSource
        {
            Id = SourceId,
            Name = "Giphy",
            Url = EndpointBase,
            Category = Categories.Gifs
        };

        // Sin key no se puede consultar la API: se devuelve la fuente vacía.
        var apiKey = config["ApiKeys:Giphy"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            logger.LogWarning("Falta la key ApiKeys:Giphy; la fuente {Source} queda vacía", SourceId);
            return source;
        }

        try
        {
            // Giphy solo acepta la key en la url de la petición (esta url nunca se exporta).
            // rating=g para mostrar solo contenido apto para todo público.
            var endpoint = $"{EndpointBase}?api_key={Uri.EscapeDataString(apiKey)}&limit={limit}&rating=g";
            await using var stream = await http.GetStreamAsync(endpoint, ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            var gifs = doc.RootElement.GetProperty("data");

            // Cada GIF es traducido a un ExportItem; el objeto original es guardado en "data".
            foreach (var gif in gifs.EnumerateArray().Take(limit))
            {
                var originalId = ProviderJson.GetId(gif, "id");
                if (originalId is null)
                    continue;

                source.Items.Add(new ExportItem
                {
                    Id = $"{SourceId}-{originalId}",
                    // Algunos GIFs vienen sin título.
                    Title = ProviderJson.GetString(gif, "title") ?? "GIF",
                    MediaType = MediaTypes.Gif,
                    CreatedAt = ProviderJson.ParseUtcOrNow(ProviderJson.GetString(gif, "import_datetime")),
                    Category = Categories.Gifs,
                    Url = ProviderJson.GetString(gif, "url"),
                    Thumbnail = GetThumbnail(gif),
                    Description = null,
                    Data = gif.Clone()
                });
            }
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            // El error es registrado y se devuelve la fuente vacía para no romper el dashboard.
            // También se atrapa el tiempo de espera agotado (HttpClient lo informa como TaskCanceledException).
            logger.LogWarning(ex, "Falló la fuente {Source}", SourceId);
        }

        return source;
    }

    // La miniatura sale de images.fixed_height.url (es el GIF animado en tamaño mediano).
    private static string? GetThumbnail(JsonElement gif)
    {
        if (gif.TryGetProperty("images", out var images)
            && images.ValueKind == JsonValueKind.Object
            && images.TryGetProperty("fixed_height", out var fixedHeight))
        {
            return ProviderJson.GetString(fixedHeight, "url");
        }

        return null;
    }
}
