using System.Text.Json.Serialization;
using Personalverwaltung.Shared.Json;

namespace Personalverwaltung.Shared.Enums;

/// <summary>
/// Bearbeitungsstatus eines Urlaubsantrags.
/// Die Zahlenwerte werden so in der Datenbank gespeichert (Spalte Status, Kapitel 6.2)
/// und dürfen deshalb nicht geändert werden.
/// </summary>
/// <remarks>
/// Im JSON erscheint der Status als Text (z. B. "Beantragt") statt als Zahl,
/// damit die Antworten in Swagger lesbar sind (Kapitel 8.1).
/// Das Attribut gilt überall, wo das Enum serialisiert wird, also in API und Client.
/// Zahlen werden beim Lesen abgelehnt (siehe UrlaubsStatusJsonConverter).
/// </remarks>
[JsonConverter(typeof(UrlaubsStatusJsonConverter))]
public enum UrlaubsStatus
{
    /// <summary>Neu erfasst; nur in diesem Status darf der Antrag geändert, genehmigt oder abgelehnt werden.</summary>
    Beantragt = 0,

    /// <summary>Vom Vorgesetzten genehmigt.</summary>
    Genehmigt = 1,

    /// <summary>Vom Vorgesetzten abgelehnt.</summary>
    Abgelehnt = 2
}
