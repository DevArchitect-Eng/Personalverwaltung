using Personalverwaltung.Shared.Enums;

namespace Personalverwaltung.Shared.Dtos;

/// <summary>
/// Urlaubsantrag, wie die API ihn zurückgibt (GET /api/urlaubsantraege).
/// </summary>
public class UrlaubsantragDto
{
    public int Id { get; set; }

    public int MitarbeiterId { get; set; }

    /// <summary>Vor- und Nachname des Mitarbeiters für die Anzeige in der Liste.</summary>
    public string MitarbeiterName { get; set; } = string.Empty;

    public DateOnly Startdatum { get; set; }

    public DateOnly Enddatum { get; set; }

    public string? Kommentar { get; set; }

    public UrlaubsStatus Status { get; set; }

    /// <summary>Zeitpunkt der Erfassung in UTC; im JSON im ISO-Format (z. B. 2026-12-07T13:30:00Z). Der Client rechnet für die Anzeige in Ortszeit um.</summary>
    public DateTime ErstelltAm { get; set; }

    /// <summary>Anzahl der Tage Mo–Fr zwischen Start- und Enddatum (inklusive), von der API berechnet.</summary>
    public int Werktage { get; set; }
}
