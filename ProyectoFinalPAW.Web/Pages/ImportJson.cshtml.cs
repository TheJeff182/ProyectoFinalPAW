
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Caching.Memory;
using ProyectoFinalPAW.Core.Export;
using ProyectoFinalPAW.Infrastructure.Services;

namespace ProyectoFinalPAW.Web.Pages
{
    public record ImportPreview(string Version, DateTime? ExportedAt, string ExportedBy, int ArticleCount);

    public class ImportJsonModel(ImportService importService, IMemoryCache cache) : PageModel
    {
        private const string CacheKeyPrefix = "import-json-";

        // Se recibe el archivo JSON seleccionado por el usuario.
        [BindProperty]
        public IFormFile? ArchivoJson { get; set; }

        // Se guarda el mensaje que se mostrará en pantalla.
        public string Mensaje { get; set; } = string.Empty;

        // Indica si la importación terminó bien (cambia el color del mensaje).
        public bool Exito { get; set; }

        // Contiene los datos principales del JSON validado antes de confirmarlo.
        public ImportPreview? Previsualizacion { get; private set; }

        // Identifica el JSON validado que se conserva temporalmente para la confirmación.
        [BindProperty]
        public string? TokenPrevisualizacion { get; set; }

        public void OnGet()
        {
        }

        // Se valida el archivo y se prepara su resumen sin guardarlo todavía en la base de datos.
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

            // Se valida el JSON y se obtiene su contenido para mostrar la previsualización.
            if (!importService.TryImport(json, out var dashboard, out var mensaje))
            {
                Mensaje = mensaje;
                return Page();
            }

            TokenPrevisualizacion = $"{CacheKeyPrefix}{Guid.NewGuid():N}";
            cache.Set(TokenPrevisualizacion, json, TimeSpan.FromMinutes(10));
            Previsualizacion = CrearPrevisualizacion(dashboard!);

            return Page();
        }

        // Se confirma la previsualización y se ejecuta el proceso existente de persistencia.
        public async Task<IActionResult> OnPostConfirmarAsync(CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(TokenPrevisualizacion)
                || !cache.TryGetValue(TokenPrevisualizacion, out string? json)
                || string.IsNullOrWhiteSpace(json))
            {
                Mensaje = "La previsualización ha caducado. Seleccione el archivo JSON nuevamente.";
                return Page();
            }

            var result = await importService.ImportAsync(json, ct);
            Mensaje = result.Message;
            Exito = result.Success;

            if (result.Success)
            {
                cache.Remove(TokenPrevisualizacion);
                TokenPrevisualizacion = null;
            }

            return Page();
        }

        // Construye el resumen visible con los metadatos y el total de artículos del JSON validado.
        private static ImportPreview CrearPrevisualizacion(DashboardExport dashboard)
        {
            var articleCount = dashboard.Sources.Sum(source => source.Items.Count);
            return new ImportPreview(
                dashboard.Version,
                dashboard.ExportedAt,
                string.IsNullOrWhiteSpace(dashboard.ExportedBy)
                    ? "No detallado"
                    : dashboard.ExportedBy,
                articleCount);
        }
    }
}
