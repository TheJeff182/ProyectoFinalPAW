using System.Text.Json;
using Microsoft.Extensions.Logging;
using ProyectoFinalPAW.Core.Export;
using ProyectoFinalPAW.Core.Interfaces;

namespace ProyectoFinalPAW.Infrastructure.Providers;

// Las obras del Art Institute of Chicago son consumidas y traducidas al formato estándar. No requiere key.
public class ArtInstituteProvider(HttpClient http, ILogger<ArtInstituteProvider> logger) : IContentProvider
{
    private const string EndpointBase = "https://api.artic.edu/api/v1/artworks";

    // Solo se piden los campos que se usan, para que la respuesta sea liviana.
    private const string Fields = "id,title,image_id,artist_display,date_display";

    public string SourceId => "artic";

    public async Task<ExportSource> GetContentAsync(int limit = 12, CancellationToken ct = default)
    {
        // Se crea la fuente con sus datos fijos.
        var source = new ExportSource
        {
            Id = SourceId,
            Name = "Art Institute of Chicago",
            Url = EndpointBase,
            Category = Categories.Imagenes
        };

        try
        {
            var endpoint = $"{EndpointBase}/search?query%5Bterm%5D%5Bis_public_domain%5D=true&limit={limit}&fields={Fields}";
            using var request = new HttpRequestMessage(HttpMethod.Get, endpoint);

            request.Headers.UserAgent.ParseAdd("MediaHub/1.0 (proyecto academico PAW)");

            using var response = await http.SendAsync(request, ct);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            var artworks = doc.RootElement.GetProperty("data");

            // Cada obra es traducida a un ExportItem; el objeto original es guardado en "data".
            foreach (var artwork in artworks.EnumerateArray().Take(limit))
            {
                var originalId = ProviderJson.GetId(artwork, "id");
                if (originalId is null)
                    continue;

                // La imagen se arma con image_id. Algunas obras no tienen imagen.
                var imageId = ProviderJson.GetString(artwork, "image_id");
                var thumbnail = imageId is null
                    ? null
                    : $"https://www.artic.edu/iiif/2/{imageId}/full/843,/0/default.jpg";

                source.Items.Add(new ExportItem
                {
                    Id = $"{SourceId}-{originalId}",
                    Title = ProviderJson.GetString(artwork, "title") ?? "Obra sin título",
                    MediaType = MediaTypes.Image,
                    // El museo no envía una fecha de publicación: se usa la fecha actual (UTC).
                    CreatedAt = DateTime.UtcNow,
                    Category = Categories.Imagenes,
                    Url = $"https://www.artic.edu/artworks/{originalId}",
                    Thumbnail = thumbnail,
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

    // La descripción se arma con el artista y la fecha de la obra.
    private static string? GetDescription(JsonElement artwork)
    {
        var parts = new[]
        {
            ProviderJson.GetString(artwork, "artist_display"),
            ProviderJson.GetString(artwork, "date_display")
        }.Where(p => p is not null);

        return ProviderJson.CleanDescription(string.Join(" · ", parts));
    }
}
