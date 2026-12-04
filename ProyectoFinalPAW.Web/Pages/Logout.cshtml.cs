using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ProyectoFinalPAW.Web.Pages;

// Se cierra la sesión. Solo acepta POST (con token antifalsificación) para que un enlace externo no pueda cerrarla.
public class LogoutModel : PageModel
{
    // Si alguien entra por la dirección, se le envía al inicio sin cerrar la sesión.
    public IActionResult OnGet() => RedirectToPage("/Index");

    public async Task<IActionResult> OnPostAsync()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToPage("/Index");
    }
}
