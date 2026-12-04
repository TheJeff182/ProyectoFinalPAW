using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using ProyectoFinalPAW.Core.Export;
using ProyectoFinalPAW.Core.Interfaces;

namespace ProyectoFinalPAW.Infrastructure.Providers;

// Las noticias de Currents API son consumidas y traducidas al formato estándar.
// Requiere la key "ApiKeys:Currents" (User Secrets). La key se envía en el header, nunca en la url exportada.
public class CurrentsProvider(HttpClient http, IConfiguration config, ILogger<CurrentsProvider> logger) : IContentProvider
{
    // La url que se exporta va sin la API key.
    private const string EndpointBase = "https://api.currentsapi.services/v1/latest-news";

    public string SourceId => "currents";

    public async Task<ExportSource> GetContentAsync(int limit = 12, CancellationToken ct = default)
    {
        // Se crea la fuente con sus datos fijos.
        var source = new ExportSource
        {
            Id = SourceId,
            Name = "Currents API",
            Url = EndpointBase,
            Category = Categories.Noticias
        };

        // Sin key no se puede consultar la API: se devuelve la fuente vacía.
        var apiKey = config["ApiKeys:Currents"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            logger.LogWarning("Falta la key ApiKeys:Currents; la fuente {Source} queda vacía", SourceId);
            return source;
        }

        try
        {
            // La key se envía en el header Authorization (Currents lo permite), así no queda en la url.
            using var request = new HttpRequestMessage(HttpMethod.Get, $"{EndpointBase}?language=es");
            request.Headers.TryAddWithoutValidation("Authorization", apiKey);

            using var response = await http.SendAsync(request, ct);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            var news = doc.RootElement.GetProperty("news");

            // Cada noticia es traducida a un ExportItem; el objeto original es guardado en "data".
            foreach (var article in news.EnumerateArray().Take(limit))
            {
                var originalId = ProviderJson.GetId(article, "id");
                if (originalId is null)
                    continue;

                // Currents envía "None" cuando la noticia no tiene imagen.
                var image = ProviderJson.GetString(article, "image");
                if (string.Equals(image, "None", StringComparison.OrdinalIgnoreCase))
                    image = null;

                source.Items.Add(new ExportItem
                {
                    Id = $"{SourceId}-{originalId}",
                    Title = ProviderJson.GetString(article, "title") ?? "Noticia",
                    MediaType = image is null ? MediaTypes.Text : MediaTypes.Image,
                    CreatedAt = ProviderJson.ParseUtcOrNow(ProviderJson.GetString(article, "published")),
                    Category = Categories.Noticias,
                    Url = ProviderJson.GetString(article, "url"),
                    Thumbnail = image,
                    Description = ProviderJson.CleanDescription(ProviderJson.GetString(article, "description")),
                    Data = article.Clone()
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
