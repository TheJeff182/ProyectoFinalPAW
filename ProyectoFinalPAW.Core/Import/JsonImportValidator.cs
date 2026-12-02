
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using ProyectoFinalPAW.Core.Export;

namespace ProyectoFinalPAW.Core.Import;

// Se valida el archivo JSON recibido de los otros grupos.
public class JsonImportValidator
{
    public bool TryValidate(
        string json,
        out DashboardExport? dashboard,
        out string error)
    {
        dashboard = null;
        error = string.Empty;

        try
        {
            // Se revisa que el archivo contenga un objeto JSON.
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object)
            {
                error = "El archivo debe contener un objeto JSON.";
                return false;
            }

            // Se comprueba la versión del contrato.
            if (!HasText(root, "version", out var version)
                || version != DashboardExport.CurrentVersion)
            {
                error = "El archivo debe utilizar la versión 1.0.";
                return false;
            }

            // Se comprueba que exista la lista de fuentes.
            if (!root.TryGetProperty("sources", out var sources)
                || sources.ValueKind != JsonValueKind.Array)
            {
                error = "El archivo debe contener una lista de fuentes.";
                return false;
            }

            // Se guardan los identificadores para detectar duplicados.
            var sourceIds = new HashSet<string>();

            // Se revisa cada fuente del archivo.
            foreach (var source in sources.EnumerateArray())
            {
                if (source.ValueKind != JsonValueKind.Object)
                {
                    error = "Cada fuente debe ser un objeto JSON.";
                    return false;
                }

                // Se comprueban los campos obligatorios de la fuente.
                if (!HasText(source, "id", out var sourceId)
                    || !HasText(source, "name", out _))
                {
                    error = "Una fuente no contiene id o name válido.";
                    return false;
                }

                // Se comprueba el formato del identificador de la fuente.
                // Solo se permiten minúsculas, números y guiones.
                if (!Regex.IsMatch(sourceId!, @"^[a-z0-9-]+$"))
                {
                    error = $"La fuente {sourceId} tiene un identificador inválido.";
                    return false;
                }

                // Se comprueba que la fuente no esté repetida en el archivo.
                if (!sourceIds.Add(sourceId!))
                {
                    error = $"La fuente {sourceId} está duplicada.";
                    return false;
                }

                // Se valida la categoría de la fuente cuando tiene un valor.
                if (source.TryGetProperty("category", out var sourceCategory)
                    && sourceCategory.ValueKind != JsonValueKind.Null)
                {
                    if (sourceCategory.ValueKind != JsonValueKind.String
                        || !Categories.All.Contains(sourceCategory.GetString()!))
                    {
                        error = $"La fuente {sourceId} contiene una categoría inválida.";
                        return false;
                    }
                }

                // Se comprueba la lista de elementos.
                if (!source.TryGetProperty("items", out var items)
                    || items.ValueKind != JsonValueKind.Array)
                {
                    error = $"La fuente {sourceId} no contiene una lista de items.";
                    return false;
                }

                // Se guardan los identificadores de los elementos.
                var itemIds = new HashSet<string>();

                // Se revisa cada elemento de la fuente.
                foreach (var item in items.EnumerateArray())
                {
                    if (item.ValueKind != JsonValueKind.Object)
                    {
                        error = $"La fuente {sourceId} contiene un item inválido.";
                        return false;
                    }

                    // Se comprueban los campos obligatorios del elemento.
                    if (!HasText(item, "id", out var itemId)
                        || !HasText(item, "title", out _)
                        || !HasText(item, "mediaType", out var mediaType))
                    {
                        error = $"Un item de {sourceId} no contiene los campos obligatorios.";
                        return false;
                    }

                    // Se valida que mediaType tenga un valor permitido.
                    if (!MediaTypes.All.Contains(mediaType!))
                    {
                        error = $"El item {itemId} contiene un mediaType inválido.";
                        return false;
                    }

                    // Se valida la categoría del item cuando tiene un valor.
                    if (item.TryGetProperty("category", out var category)
                        && category.ValueKind != JsonValueKind.Null)
                    {
                        if (category.ValueKind != JsonValueKind.String
                            || !Categories.All.Contains(category.GetString()!))
                        {
                            error = $"El item {itemId} contiene una categoría inválida.";
                            return false;
                        }
                    }

                    // Se comprueba que la fecha tenga formato UTC.
                    if (!HasText(item, "createdAt", out var createdAt)
                        || !createdAt!.EndsWith("Z")
                        || !DateTimeOffset.TryParse(
                            createdAt,
                            CultureInfo.InvariantCulture,
                            DateTimeStyles.None,
                            out _))
                    {
                        error = $"El item {itemId} tiene una fecha inválida.";
                        return false;
                    }

                    // Se comprueba que no existan IDs repetidos
                    // dentro de la misma fuente.
                    if (!itemIds.Add(itemId!))
                    {
                        error = $"El item {itemId} está duplicado en {sourceId}.";
                        return false;
                    }

                    // Si existe data, debe ser un objeto JSON o null.
                    if (item.TryGetProperty("data", out var data)
                        && data.ValueKind != JsonValueKind.Object
                        && data.ValueKind != JsonValueKind.Null)
                    {
                        error = $"El item {itemId} contiene data inválida.";
                        return false;
                    }
                }
            }

            // Se convierte el JSON validado al modelo del proyecto.
            dashboard = DashboardExport.FromJson(json);

            if (dashboard == null)
            {
                error = "No se pudo convertir el archivo JSON.";
                return false;
            }

            return true;
        }
        catch (JsonException)
        {
            error = "El archivo no contiene un JSON válido.";
            return false;
        }
        catch (FormatException)
        {
            error = "El archivo contiene un formato de datos inválido.";
            return false;
        }
    }

    // Se comprueba que una propiedad exista y contenga texto.
    private static bool HasText(
        JsonElement element,
        string propertyName,
        out string? value)
    {
        value = null;

        if (!element.TryGetProperty(propertyName, out var property)
            || property.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        value = property.GetString();

        return !string.IsNullOrWhiteSpace(value);
    }
}
