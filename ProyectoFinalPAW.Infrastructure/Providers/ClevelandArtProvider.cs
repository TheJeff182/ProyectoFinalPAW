using System.Text.Json;
using Microsoft.Extensions.Logging;
using ProyectoFinalPAW.Core.Export;
using ProyectoFinalPAW.Core.Interfaces;

namespace ProyectoFinalPAW.Infrastructure.Providers;

public class ClevelandArtProvider(HttpClient http, ILogger<ClevelandArtProvider> logger) : IContentProvider
{
    private const string EndpointBase = "https://openaccess-api.clevelandart.org/api/artworks/";

    public string SourceId => "cleveland-art";

    public async Task<ExportSource> GetContentAsync(int limit = 12, CancellationToken ct = default)
    {
        // Se crea la fuente con sus datos fijos.
        var source = new ExportSource
        {
            Id = SourceId,
            Name = "Cleveland Museum of Art",
            Url = EndpointBase,
            Category = Categories.Imagenes
        };

        try
        {
            // cc0 = solo obras con imagen de uso libre; has_image=1 = solo obras con imagen; type=Painting = pinturas.
            var endpoint = $"{EndpointBase}?cc0&has_image=1&type=Painting&limit={limit}";
            await using var stream = await http.GetStreamAsync(endpoint, ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            var artworks = doc.RootElement.GetProperty("data");

            // Cada obra es traducida a un ExportItem; el objeto original es guardado en "data".
            foreach (var artwork in artworks.EnumerateArray().Take(limit))
            {
                var originalId = ProviderJson.GetId(artwork, "id");
                if (originalId is null)
                    continue;

                source.Items.Add(new ExportItem
                {
                    Id = $"{SourceId}-{originalId}",
                    Title = ProviderJson.GetString(artwork, "title") ?? "Obra sin título",
                    MediaType = MediaTypes.Image,
                    // El museo no envía una fecha de publicación: se usa la fecha actual (UTC).
                    CreatedAt = DateTime.UtcNow,
                    Category = Categories.Imagenes,
                    Url = ProviderJson.GetString(artwork, "url"),
                    Thumbnail = GetThumbnail(artwork),
                    Description = GetDescription(artwork),
                    Data = artwork.Clone()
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

    // La miniatura sale de images.web.url.
    private static string? GetThumbnail(JsonElement artwork)
    {
        if (artwork.TryGetProperty("images", out var images)
            && images.ValueKind == JsonValueKind.Object
            && images.TryGetProperty("web", out var web))
        {
            return ProviderJson.GetString(web, "url");
        }

        return null;
    }

    // La descripción se arma con el primer autor y la fecha de la obra.
    private static string? GetDescription(JsonElement artwork)
    {
        string? creator = null;

        if (artwork.TryGetProperty("creators", out var creators)
            && creators.ValueKind == JsonValueKind.Array
            && creators.GetArrayLength() > 0)
        {
            creator = ProviderJson.GetString(creators[0], "description");
        }

        var parts = new[] { creator, ProviderJson.GetString(artwork, "creation_date") }
            .Where(p => p is not null);

        return ProviderJson.CleanDescription(string.Join(" · ", parts));
    }
}
