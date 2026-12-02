namespace ProyectoFinalPAW.Core.Entities;

// Se representa una fuente de contenido guardada en la base de datos (una API o un grupo que exportó un JSON).
public class ContentSource
{
    // El source.id del estándar es la clave primaria (por ejemplo "tvmaze", "imgflip").
    public string Id { get; set; } = string.Empty;

    // Nombre visible de la fuente.
    public string Name { get; set; } = string.Empty;

    // Campos opcionales de la fuente.
    public string? Url { get; set; }
    public string? Category { get; set; }

    // Contenidos guardados que pertenecen a esta fuente.
    public List<ContentItem> Items { get; set; } = [];
}
