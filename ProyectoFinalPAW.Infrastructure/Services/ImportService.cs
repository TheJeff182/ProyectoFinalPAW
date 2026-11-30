
using ProyectoFinalPAW.Core.Export;
using ProyectoFinalPAW.Core.Import;

namespace ProyectoFinalPAW.Infrastructure.Services;

// Se coordina la importación de archivos JSON de otros grupos.
public class ImportService
{
    // Se utiliza el validador del contrato JSON 1.0.
    private readonly JsonImportValidator _validator = new();

    // Se valida el JSON y se obtiene su contenido.
    public bool TryImport(
        string json,
        out DashboardExport? dashboard,
        out string mensaje)
    {
        // Se comprueba que el archivo cumpla las validaciones.
        if (!_validator.TryValidate(json, out dashboard, out var error))
        {
            mensaje = $"Error de validación: {error}";
            return false;
        }

        // Se cuentan las fuentes y los elementos recibidos.
        var totalFuentes = dashboard!.Sources.Count;
        var totalElementos = dashboard.Sources.Sum(
            source => source.Items.Count);

        mensaje = $"JSON válido. Fuentes: {totalFuentes}. Elementos: {totalElementos}.";

        return true;
    }
}
