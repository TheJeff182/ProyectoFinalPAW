using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using ProyectoFinalPAW.Core.Export;
using ProyectoFinalPAW.Core.Interfaces;

namespace ProyectoFinalPAW.Infrastructure.Providers;

// Las fotos seleccionadas (curated) de Pexels son consumidas y traducidas al formato estándar.
// Requiere la key "ApiKeys:Pexels" (User Secrets). La key va en el header Authorization, no en la url.
public class PexelsProvider(HttpClient http, IConfiguration config, ILogger<PexelsProvider> logger) : IContentProvider
{
    private const string EndpointBase = "https://api.pexels.com/v1/curated";

    public string SourceId => "pexels";

    public async Task<ExportSource> GetContentAsync(int limit = 12, CancellationToken ct = default)
    {
        // Se crea la fuente con sus datos fijos.
        var source = new ExportSource
        {
            Id = SourceId,
            Name = "Pexels",
            Url = EndpointBase,
            Category = Categories.Imagenes
        };

        // Sin key no se puede consultar la API: se devuelve la fuente vacía.
        var apiKey = config["ApiKeys:Pexels"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            logger.LogWarning("Falta la key ApiKeys:Pexels; la fuente {Source} queda vacía", SourceId);
            return source;
        }

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"{EndpointBase}?per_page={limit}");
            request.Headers.TryAddWithoutValidation("Authorization", apiKey);

            using var response = await http.SendAsync(request, ct);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            var photos = doc.RootElement.GetProperty("photos");

            // Cada foto es traducida a un ExportItem; el objeto original es guardado en "data".
            foreach (var photo in photos.EnumerateArray().Take(limit))
            {
                var originalId = ProviderJson.GetId(photo, "id");
                if (originalId is null)
                    continue;

                var photographer = ProviderJson.GetString(photo, "photographer");

                source.Items.Add(new ExportItem
                {
                    Id = $"{SourceId}-{originalId}",
                    // title ← alt. Si la foto no tiene texto alternativo, se usa el nombre del fotógrafo.
                    Title = ProviderJson.GetString(photo, "alt")
                            ?? (photographer is null ? "Foto" : $"Foto de {photographer}"),
                    MediaType = MediaTypes.Image,
                    // Pexels no envía fecha: se usa la fecha actual (UTC).
                    CreatedAt = DateTime.UtcNow,
                    Category = Categories.Imagenes,
                    Url = ProviderJson.GetString(photo, "url"),
                    Thumbnail = GetThumbnail(photo),
                    Description = photographer is null ? null : $"Fotografía de {photographer} en Pexels",
                    Data = photo.Clone()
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

    // La miniatura sale de src.medium.
    private static string? GetThumbnail(JsonElement photo)
    {
        return photo.TryGetProperty("src", out var src) ? ProviderJson.GetString(src, "medium") : null;
    }
}
