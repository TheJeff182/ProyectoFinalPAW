using System.Text.Json;
using Microsoft.Extensions.Logging;
using ProyectoFinalPAW.Core.Export;
using ProyectoFinalPAW.Core.Interfaces;

namespace ProyectoFinalPAW.Infrastructure.Providers;

public class PicsumProvider(HttpClient http, ILogger<PicsumProvider> logger) : IContentProvider
{
    private const string EndpointBase = "https://picsum.photos/v2/list";

    public string SourceId => "picsum";

    public async Task<ExportSource> GetContentAsync(int limit = 12, CancellationToken ct = default)
    {
        // Se crea la fuente con sus datos fijos.
        var source = new ExportSource
        {
            Id = SourceId,
            Name = "Lorem Picsum",
            Url = EndpointBase,
            Category = Categories.Imagenes
        };

        try
        {
            // Se pide una página al azar para que las fotos cambien cada vez que vence la caché.
            var page = Random.Shared.Next(1, 30);
            await using var stream = await http.GetStreamAsync($"{EndpointBase}?page={page}&limit={limit}", ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

            // Cada foto es traducida a un ExportItem; el objeto original es guardado en "data".
            foreach (var photo in doc.RootElement.EnumerateArray().Take(limit))
            {
                var originalId = ProviderJson.GetId(photo, "id");
                if (originalId is null)
                    continue;

                var author = ProviderJson.GetString(photo, "author");

                source.Items.Add(new ExportItem
                {
                    Id = $"{SourceId}-{originalId}",
                    Title = author is null ? "Foto" : $"Foto de {author}",
                    MediaType = MediaTypes.Image,
                    // Picsum no envía fecha: se usa la fecha actual (UTC).
                    CreatedAt = DateTime.UtcNow,
                    Category = Categories.Imagenes,
                    // url = página original de la foto en Unsplash.
                    Url = ProviderJson.GetString(photo, "url"),
                    // Miniatura de 400x300 armada con el id (más liviana que la foto original).
                    Thumbnail = $"https://picsum.photos/id/{originalId}/400/300",
                    Description = author is null ? null : $"Fotografía de {author} (Unsplash)",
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
}