namespace ProyectoFinalPAW.Core.Entities;

// Se representa un usuario que puede iniciar sesión. Los usuarios son predefinidos (no hay registro).
public class Usuario
{
    // Clave primaria interna (autoincremental). Se guarda como texto en Favorites.UserId.
    public int Id { get; set; }

    // Nombre con el que se inicia sesión. Se guarda en minúsculas y no se puede repetir.
    public string NombreUsuario { get; set; } = string.Empty;

    // Nombre que se muestra en la barra de navegación.
    public string NombreCompleto { get; set; } = string.Empty;

    // Contraseña cifrada con PasswordHasher (PBKDF2 con sal). Nunca se guarda la contraseña en texto plano.
    public string PasswordHash { get; set; } = string.Empty;

    // Un usuario inactivo no puede iniciar sesión.
    public bool Activo { get; set; } = true;

    // Fecha (UTC) en que se creó el usuario.
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
