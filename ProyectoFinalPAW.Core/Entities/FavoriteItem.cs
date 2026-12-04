namespace ProyectoFinalPAW.Core.Entities;

// Se relaciona un usuario con un contenido que marcó como favorito.
public class FavoriteItem
{
    // Clave primaria interna de la base de datos (autoincremental).
    public int Id { get; set; }

    // Id del usuario dueño del favorito. Se toma siempre del usuario autenticado en el servidor, nunca del navegador.
    // Es texto para ser compatible con ASP.NET Core Identity.
    public string UserId { get; set; } = string.Empty;

    // Contenido marcado como favorito.
    public int ContentItemId { get; set; }
    public ContentItem? ContentItem { get; set; }

    // Campo binario is_favorite: true = es favorito, false = el usuario lo quitó.
    public bool IsFavorite { get; set; } = true;

    // Fechas (UTC) en que se creó y se modificó por última vez el favorito.
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
