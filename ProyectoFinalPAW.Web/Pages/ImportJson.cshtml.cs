
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ProyectoFinalPAW.Infrastructure.Services;

namespace ProyectoFinalPAW.Web.Pages
{
    public class ImportJsonModel : PageModel
    {
        // Se recibe el archivo JSON seleccionado por el usuario.
        [BindProperty]
        public IFormFile? ArchivoJson { get; set; }

        // Se guarda el mensaje que se mostrará en pantalla.
        public string Mensaje { get; set; } = string.Empty;

        public void OnGet()
        {
        }

        // Se procesa el archivo enviado desde el formulario.
        public async Task<IActionResult> OnPostAsync()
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
            var json = await reader.ReadToEndAsync();

            // Se utiliza el validador del contrato JSON 1.0.
            var importService = new ImportService();

            // Se utiliza el servicio para validar el JSON recibido.
            importService.TryImport(json, out _, out var mensaje);
            Mensaje = mensaje;

            return Page();
        }
    }
}
