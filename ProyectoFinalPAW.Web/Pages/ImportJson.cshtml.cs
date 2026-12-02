
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ProyectoFinalPAW.Infrastructure.Services;

namespace ProyectoFinalPAW.Web.Pages
{
    public class ImportJsonModel(ImportService importService) : PageModel
    {
        // Se recibe el archivo JSON seleccionado por el usuario.
        [BindProperty]
        public IFormFile? ArchivoJson { get; set; }

        // Se guarda el mensaje que se mostrará en pantalla.
        public string Mensaje { get; set; } = string.Empty;

        // Indica si la importación terminó bien (cambia el color del mensaje).
        public bool Exito { get; set; }

        public void OnGet()
        {
        }

        // Se procesa el archivo enviado desde el formulario.
        public async Task<IActionResult> OnPostAsync(CancellationToken ct)
        {
            // Se comprueba que el usuario haya seleccionado un archivo.
            if (ArchivoJson == null || ArchivoJson.Length == 0)
            {
                Mensaje = "Debe seleccionar un archivo JSON.";
                return Page();
            }

            // Se comprueba la extensión del archivo.
            if (!string.Equals(
                Path.GetExtension(ArchivoJson.FileName),
                ".json",
                StringComparison.OrdinalIgnoreCase))
            {
                Mensaje = "El archivo debe tener extensión .json.";
                return Page();
            }

            // Se limita el tamaño del archivo a 5 MB.
            if (ArchivoJson.Length > 5 * 1024 * 1024)
            {
                Mensaje = "El archivo no puede superar los 5 MB.";
                return Page();
            }

            // Se lee el contenido del archivo seleccionado.
            using var reader = new StreamReader(ArchivoJson.OpenReadStream());
            var json = await reader.ReadToEndAsync(ct);

            // Se valida el JSON y, si es correcto, se guarda en la base de datos sin duplicados.
            var result = await importService.ImportAsync(json, ct);
            Mensaje = result.Message;
            Exito = result.Success;

            return Page();
        }
    }
}
