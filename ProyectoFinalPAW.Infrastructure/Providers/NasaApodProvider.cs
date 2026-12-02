using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using ProyectoFinalPAW.Core.Export;
using ProyectoFinalPAW.Core.Interfaces;

namespace ProyectoFinalPAW.Infrastructure.Providers;

// Las imágenes astronómicas del día (APOD) de la NASA son consumidas y traducidas al formato estándar.
// Usa la key "ApiKeys:Nasa" (User Secrets). Si no existe se usa DEMO_KEY, que tiene un límite bajo de peticiones.
public class NasaApodProvider(HttpClient http, IConfiguration config, ILogger<NasaApodProvider> logger) : IContentProvider
{
    // La url que se exporta va sin la API key.
    private const string EndpointBase = "https://api.nasa.gov/planetary/apod";

    public string SourceId => "nasa-apod";

    public async Task<ExportSource> GetContentAsync(int limit = 12, CancellationToken ct = default)
    {
        // Se crea la fuente con sus datos fijos.
        var source = new ExportSource
        {
            Id = SourceId,
            Name = "NASA APOD",
            Url = EndpointBase,
            Category = Categories.Ciencia
        };

        var apiKey = config["ApiKeys:Nasa"];
        if (string.IsNullOrWhiteSpace(apiKey))
            apiKey = "DEMO_KEY";

        try
        {
            
            var endDate = DateTime.UtcNow.Date.AddDays(-1);
            var startDate = endDate.AddDays(-(limit - 1));
            var endpoint = $"{EndpointBase}?api_key={Uri.EscapeDataString(apiKey)}" +
                           $"&start_date={startDate:yyyy-MM-dd}&end_date={endDate:yyyy-MM-dd}&thumbs=true";
            await using var stream = await http.GetStreamAsync(endpoint, ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

            // Con count, la API puede repetir una fecha: se evita agregar dos veces el mismo id.
            var ids = new HashSet<string>();

            // Cada imagen es traducida a un ExportItem; el objeto original es guardado en "data".
            foreach (var apod in doc.RootElement.EnumerateArray().Take(limit))
            {
                // El id original es la fecha (por ejemplo 2026-10-14).
                var date = ProviderJson.GetString(apod, "date");
                if (date is null || !ids.Add(date))
                    continue;

                var isVideo = ProviderJson.GetString(apod, "media_type") == "video";

                source.Items.Add(new ExportItem
                {
                    Id = $"{SourceId}-{date}",
                    Title = ProviderJson.GetString(apod, "title") ?? "Imagen del día",
                    MediaType = isVideo ? MediaTypes.Video : MediaTypes.Image,
                    CreatedAt = ProviderJson.ParseUtcOrNow(date),
                    Category = Categories.Ciencia,
             
                    Url = ProviderJson.GetString(apod, "hdurl") ?? ProviderJson.GetString(apod, "url"),
                    
                    Thumbnail = isVideo
                        ? ProviderJson.GetString(apod, "thumbnail_url")
                        : ProviderJson.GetString(apod, "url"),
                    Description = ProviderJson.CleanDescription(ProviderJson.GetString(apod, "explanation")),
                    Data = apod.Clone()
                });
            }
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Falló la fuente {Source}", SourceId);
        }

        return source;
    }
}
