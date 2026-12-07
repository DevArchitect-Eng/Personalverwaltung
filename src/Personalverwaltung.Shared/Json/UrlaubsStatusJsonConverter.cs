using System.Text.Json.Serialization;
using Personalverwaltung.Shared.Enums;

namespace Personalverwaltung.Shared.Json;

/// <summary>
/// Schreibt und liest <see cref="UrlaubsStatus"/> im JSON nur als Text (z. B. "Beantragt").
/// </summary>
/// <remarks>
/// Der Standard-JsonStringEnumConverter würde zusätzlich Zahlen annehmen, auch ungültige wie 7.
/// Mit allowIntegerValues: false führt so ein Wert zu einer JsonException (400) statt zu einem
/// Status, den es nicht gibt. Eine eigene Klasse ist nötig, weil das Attribut am Enum nur
/// Converter ohne Konstruktor-Parameter einbinden kann.
/// </remarks>
public class UrlaubsStatusJsonConverter : JsonStringEnumConverter<UrlaubsStatus>
{
    public UrlaubsStatusJsonConverter() : base(namingPolicy: null, allowIntegerValues: false)
    {
    }
}
