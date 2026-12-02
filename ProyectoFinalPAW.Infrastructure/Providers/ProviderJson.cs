using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ProyectoFinalPAW.Infrastructure.Providers;

// Se agrupan funciones pequeñas que usan los Providers para leer el JSON de las APIs sin repetir código.
internal static partial class ProviderJson
{
    // Se obtiene un texto de una propiedad. Devuelve null si no existe, no es texto o está vacío.
    public static string? GetString(JsonElement element, string property)
    {
        if (element.ValueKind != JsonValueKind.Object
            || !element.TryGetProperty(property, out var value)
            || value.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var text = value.GetString();
        return string.IsNullOrWhiteSpace(text) ? null : text;
    }

    // Se obtiene el id original como texto, sea número o texto en la API.
    public static string? GetId(JsonElement element, string property)
    {
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(property, out var value))
            return null;

        return value.ValueKind switch
        {
            JsonValueKind.Number => value.GetRawText(),
            JsonValueKind.String => string.IsNullOrWhiteSpace(value.GetString()) ? null : value.GetString(),
            _ => null
        };
    }

    // Se convierte una fecha de la API a UTC. Si no se puede leer, se usa la fecha actual (UTC).
    // Las fechas sin zona horaria se toman como UTC.
    public static DateTime ParseUtcOrNow(string? text)
    {
        if (!string.IsNullOrWhiteSpace(text))
        {
            // Algunas APIs envían la zona como "+0000" (sin dos puntos); se convierte a "+00:00".
            var normalized = OffsetWithoutColonRegex().Replace(text.Trim(), "$1$2:$3");

            if (DateTimeOffset.TryParse(normalized, CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal, out var date))
            {
                return date.UtcDateTime;
            }
        }

        return DateTime.UtcNow;
    }

    // Se limpia un texto para la descripción: se quitan etiquetas HTML y se recorta si es muy largo.
    public static string? CleanDescription(string? text, int maxLength = 300)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;

        var clean = WebUtility.HtmlDecode(HtmlTagRegex().Replace(text, string.Empty));
        clean = WhitespaceRegex().Replace(clean, " ").Trim();

        if (clean.Length == 0)
            return null;

        return clean.Length <= maxLength ? clean : clean[..maxLength].TrimEnd() + "…";
    }

    [GeneratedRegex("<.*?>", RegexOptions.Singleline)]
    private static partial Regex HtmlTagRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();

    [GeneratedRegex(@"([+-])(\d{2})(\d{2})$")]
    private static partial Regex OffsetWithoutColonRegex();
}
