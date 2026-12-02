using System.Security.Claims;

namespace ProyectoFinalPAW.Web.Services;

// Se define cómo se obtiene el usuario que está usando la aplicación.
public interface ICurrentUser
{
    // Id del usuario autenticado, o null si no hay nadie con sesión iniciada.
    string? UserId { get; }
}

// Se lee el id del usuario desde la sesión (la cookie del login), nunca desde datos enviados por el navegador.
public class CurrentUser(IHttpContextAccessor accessor, IWebHostEnvironment env) : ICurrentUser
{
    // TEMPORAL: usuario de prueba para desarrollar mientras el login no esté integrado.
    // Se usa solo en Development. Al integrar el login se borra esta constante y el bloque que la usa.
    private const string DevUserId = "usuario-prueba";

    public string? UserId
    {
        get
        {
            // Con el login real (Identity), el id del usuario viene en este claim.
            var id = accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!string.IsNullOrEmpty(id))
                return id;

            // TEMPORAL: sin login, en desarrollo se usa el usuario de prueba.
            return env.IsDevelopment() ? DevUserId : null;
        }
    }
}
