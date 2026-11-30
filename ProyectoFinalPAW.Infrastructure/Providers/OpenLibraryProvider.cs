
using System.Text.Json;
using Microsoft.Extensions.Logging;
using ProyectoFinalPAW.Core.Export;
using ProyectoFinalPAW.Core.Interfaces;

namespace ProyectoFinalPAW.Infrastructure.Providers;

// Los libros de Open Library son consumidos y traducidos al formato estándar.
public class OpenLibraryProvider(
    HttpClient http,
    ILogger<OpenLibraryProvider> logger) : IContentProvider
{
    private const string Endpoint =
        "https://openlibrary.org/search.json?q=programming&limit=12";

    public string SourceId => "open-library";

    public async Task<ExportSource> GetContentAsync(
        int limit = 12,
        CancellationToken ct = default)
    {
        // Se crea la fuente con sus datos fijos.
        var source = new ExportSource
        {
            Id = SourceId,
            Name = "Open Library",
            Url = "https://openlibrary.org/search.json",
            Category = Categories.Libros
        };

        try
        {
            // La respuesta de la API es descargada y leída como JSON.
            await using var stream =
                await http.GetStreamAsync(Endpoint, ct);

            using var doc = await JsonDocument.ParseAsync(
                stream, cancellationToken: ct);

            // Los libros se encuentran dentro de la propiedad "docs".
            var books = doc.RootElement.GetProperty("docs");

            // Cada libro es traducido a un ExportItem.
            foreach (var book in books.EnumerateArray().Take(limit))
            {
                // Se obtiene el identificador y el título del libro.
                var key = book.GetProperty("key").GetString() ?? "";
                var title = book.GetProperty("title").GetString() ?? "Libro";

                // Se obtiene la portada del libro si está disponible.
                string? thumbnail = null;

                if (book.TryGetProperty("cover_i", out var cover))
                {
                    thumbnail =
                        $"https://covers.openlibrary.org/b/id/{cover.GetInt32()}-M.jpg";
                }

                // Se obtiene el año de publicación o se usa el año actual.
                var year = book.TryGetProperty(
                    "first_publish_year", out var publishYear)
                    ? publishYear.GetInt32()
                    : DateTime.UtcNow.Year;

                // Se agrega el libro al formato estándar del proyecto.
                // El objeto JSON original se conserva dentro de "Data".
                source.Items.Add(new ExportItem
                {
                    Id = $"{SourceId}-{key.Replace("/works/", "")}",
                    Title = title,
                    MediaType = MediaTypes.Text,
                    CreatedAt = new DateTime(
                        year, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                    Category = Categories.Libros,
                    Url = $"https://openlibrary.org{key}",
                    Thumbnail = thumbnail,
                    Data = book.Clone()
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
