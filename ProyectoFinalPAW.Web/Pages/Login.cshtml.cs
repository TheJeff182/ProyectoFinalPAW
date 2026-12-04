using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ProyectoFinalPAW.Infrastructure.Services;

namespace ProyectoFinalPAW.Web.Pages;

// Se inicia sesión con un usuario predefinido de la tabla Usuarios. No existe la opción de registrarse.
[AllowAnonymous]
public class LoginModel(AuthService auth) : PageModel
{
    // Datos que llegan del formulario.
    [BindProperty]
    public LoginInput Input { get; set; } = new();

    // Página a la que se vuelve después de iniciar sesión.
    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public IActionResult OnGet()
    {
        // Si ya hay una sesión iniciada, no tiene sentido mostrar el login.
        if (User.Identity?.IsAuthenticated == true)
            return LocalRedirect(SafeReturnUrl());

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return Page();

        var usuario = await auth.ValidarCredencialesAsync(Input.NombreUsuario, Input.Contrasena, ct);

        if (usuario is null)
        {
            // Mismo mensaje para usuario inexistente y contraseña incorrecta, para no revelar qué usuarios existen.
            ModelState.AddModelError(string.Empty, "Usuario o contraseña incorrectos.");
            return Page();
        }

        // Se arma la identidad del usuario. El id es el que usan los favoritos (Favorites.UserId).
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new(ClaimTypes.Name, usuario.NombreUsuario),
            new(ClaimTypes.GivenName, usuario.NombreCompleto)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

        // Se crea la cookie de sesión. Con "Recordarme" la cookie sobrevive al cerrar el navegador.
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = Input.Recordarme });

        return LocalRedirect(SafeReturnUrl());
    }

    // Solo se redirige a direcciones de esta misma aplicación.
    private string SafeReturnUrl() => Url.IsLocalUrl(ReturnUrl) ? ReturnUrl! : "/";

    public class LoginInput
    {
        [Required(ErrorMessage = "Ingrese el usuario.")]
        [Display(Name = "Usuario")]
        public string NombreUsuario { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingrese la contraseña.")]
        [DataType(DataType.Password)]
        [Display(Name = "Contraseña")]
        public string Contrasena { get; set; } = string.Empty;

        [Display(Name = "Recordarme")]
        public bool Recordarme { get; set; }
    }
}
