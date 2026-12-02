using Microsoft.EntityFrameworkCore;
using ProyectoFinalPAW.Core.Export;
using ProyectoFinalPAW.Core.Import;
using ProyectoFinalPAW.Core.Interfaces;

namespace ProyectoFinalPAW.Infrastructure.Services;

// Se informa si la importación funcionó y el mensaje que se muestra en pantalla.
public record ImportResult(bool Success, string Message);

// Se coordina la importación de archivos JSON de otros grupos.
public class ImportService(IContentRepository content)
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

    // Se valida el JSON y, si es válido, se guarda en la base de datos sin duplicar (upsert).
    // Si el archivo no es válido, no se guarda nada.
    public async Task<ImportResult> ImportAsync(string json, CancellationToken ct = default)
    {
        if (!TryImport(json, out var dashboard, out var mensaje))
            return new ImportResult(false, mensaje);

        var inserted = 0;
        var updated = 0;

        try
        {
            // Cada fuente se guarda con sus items: los nuevos se insertan y los que ya existían se actualizan.
            foreach (var source in dashboard!.Sources)
            {
                var result = await content.UpsertSourceAsync(source, ct);
                inserted += result.Inserted;
                updated += result.Updated;
            }
        }
        catch (DbUpdateException)
        {
            return new ImportResult(false, "No se pudo guardar en la base de datos. Intente de nuevo.");
        }

        return new ImportResult(true,
            $"Importación completada. Fuentes: {dashboard.Sources.Count}. " +
            $"Elementos nuevos: {inserted}. Elementos actualizados: {updated}.");
    }
}
