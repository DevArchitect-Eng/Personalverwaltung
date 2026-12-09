using System.Text.Json;
using Personalverwaltung.Shared.Json;

namespace Personalverwaltung.Tests.Api;

/// <summary>
/// JSON-Einstellungen für die Integrationstests: dieselben, die API und Client verwenden.
/// </summary>
/// <remarks>
/// Die API liest und schreibt Datumswerte als dd-MM-yyyy (DateOnlyJsonConverter, siehe Program.cs).
/// Ohne den Converter würden die Tests Datumswerte als yyyy-MM-dd senden, und die API würde mit 400
/// antworten. JsonSerializerDefaults.Web entspricht den Standardeinstellungen von
/// PostAsJsonAsync/ReadFromJsonAsync (camelCase, Groß-/Kleinschreibung egal).
/// </remarks>
public static class ApiJson
{
    public static readonly JsonSerializerOptions Optionen = new(JsonSerializerDefaults.Web)
    {
        Converters = { new DateOnlyJsonConverter() }
    };
}
