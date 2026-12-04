using System.Security.Claims;

namespace ProyectoFinalPAW.Web.Services;

// Se define cómo se obtiene el usuario que está usando la aplicación.
public interface ICurrentUser
{
    // Id del usuario autenticado (Usuarios.Id como texto), o null si no hay nadie con sesión iniciada.
    string? UserId { get; }
}

// Se lee el id del usuario desde la cookie del login, nunca desde datos enviados por el navegador.
public class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public string? UserId
    {
        get
        {
            var user = accessor.HttpContext?.User;
            if (user?.Identity?.IsAuthenticated != true)
                return null;

            // Al iniciar sesión, el id del usuario se guarda en este claim (ver Pages/Login.cshtml.cs).
            var id = user.FindFirstValue(ClaimTypes.NameIdentifier);
            return string.IsNullOrEmpty(id) ? null : id;
        }
    }
}
