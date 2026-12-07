using Personalverwaltung.Shared.Enums;

namespace Personalverwaltung.Api.Models;

/// <summary>
/// Urlaubsantrag eines Mitarbeiters (Tabelle Urlaubsantrag, Kapitel 6.2).
/// </summary>
public class Urlaubsantrag
{
    /// <summary>Primärschlüssel, wird von der Datenbank vergeben.</summary>
    public int Id { get; set; }

    /// <summary>Fremdschlüssel auf den Mitarbeiter, der den Antrag gestellt hat.</summary>
    public int MitarbeiterId { get; set; }

    /// <summary>Erster Urlaubstag; in der Datenbank als Text dd-MM-yyyy gespeichert.</summary>
    public DateOnly Startdatum { get; set; }

    /// <summary>Letzter Urlaubstag (inklusive); muss ≥ Startdatum sein (Regel R4, Prüfung im Service).</summary>
    public DateOnly Enddatum { get; set; }

    /// <summary>Optionaler Kommentar, max. 250 Zeichen.</summary>
    public string? Kommentar { get; set; }

    /// <summary>Bearbeitungsstatus; ein neuer Antrag ist immer "Beantragt".</summary>
    public UrlaubsStatus Status { get; set; } = UrlaubsStatus.Beantragt;

    /// <summary>Zeitpunkt der Erfassung in UTC; der Client rechnet für die Anzeige in Ortszeit um.</summary>
    public DateTime ErstelltAm { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Zählt die Werktage (Montag bis Freitag) von Startdatum bis Enddatum, beide Tage inklusive.
    /// Feiertage werden bewusst nicht berücksichtigt (ein Feiertagskalender ist eine mögliche Erweiterung).
    /// </summary>
    /// <returns>Anzahl der Werktage; 0, wenn das Enddatum vor dem Startdatum liegt.</returns>
    public int BerechneWerktage()
    {
        var anzahl = 0;

        // Jeden Tag des Zeitraums einzeln prüfen. Urlaubszeiträume sind kurz,
        // deshalb ist die einfache Schleife verständlicher als eine Formel.
        for (var tag = Startdatum; tag <= Enddatum; tag = tag.AddDays(1))
        {
            if (tag.DayOfWeek != DayOfWeek.Saturday && tag.DayOfWeek != DayOfWeek.Sunday)
            {
                anzahl++;
            }
        }

        return anzahl;
    }
}
