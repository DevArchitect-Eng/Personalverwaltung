using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Personalverwaltung.Shared.Json;

/// <summary>
/// Liest und schreibt <see cref="DateOnly"/> im JSON im Format dd-MM-yyyy (z. B. "21-12-2026").
/// </summary>
/// <remarks>
/// Ohne diesen Converter würde System.Text.Json das ISO-Format yyyy-MM-dd verwenden.
/// API und Client registrieren denselben Converter, damit beide Seiten dasselbe Format sprechen.
/// </remarks>
public class DateOnlyJsonConverter : JsonConverter<DateOnly>
{
    /// <summary>Das einheitliche Datumsformat in Datenbank, JSON und Oberfläche.</summary>
    public const string Format = "dd-MM-yyyy";

    public override DateOnly Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        // Ein Datum muss als Text kommen. Bei einer Zahl oder einem Objekt würde GetString()
        // eine InvalidOperationException werfen, die ASP.NET Core als 500 statt 400 meldet.
        if (reader.TokenType != JsonTokenType.String)
        {
            throw new JsonException($"Ungültiges Datum. Erwartet wird ein Text im Format {Format}, z. B. 21-12-2026.");
        }

        var text = reader.GetString();

        // TryParseExact akzeptiert nur genau dieses Format. "2026-12-21" oder "31-02-2026"
        // werden also abgelehnt, statt still ein falsches Datum zu erzeugen.
        // InvariantCulture sorgt dafür, dass das Ergebnis nicht von den Ländereinstellungen des Rechners abhängt.
        if (DateOnly.TryParseExact(text, Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var datum))
        {
            return datum;
        }

        // Eine JsonException führt in ASP.NET Core zu einer 400-Antwort mit Feldfehler.
        throw new JsonException($"Ungültiges Datum \"{text}\". Erwartet wird das Format {Format}, z. B. 21-12-2026.");
    }

    public override void Write(Utf8JsonWriter writer, DateOnly value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString(Format, CultureInfo.InvariantCulture));
    }
}
