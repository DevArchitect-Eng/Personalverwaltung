namespace Personalverwaltung.Api.Models;

/// <summary>
/// Mitarbeiter mit Stammdaten (Tabelle Mitarbeiter, Kapitel 6.2).
/// Jeder Mitarbeiter gehört genau einer Abteilung an.
/// </summary>
public class Mitarbeiter
{
    /// <summary>Primärschlüssel, wird von der Datenbank vergeben.</summary>
    public int Id { get; set; }

    /// <summary>Pflicht, max. 50 Zeichen.</summary>
    public string Vorname { get; set; } = string.Empty;

    /// <summary>Pflicht, max. 50 Zeichen.</summary>
    public string Nachname { get; set; } = string.Empty;

    /// <summary>Dienstliche E-Mail, Pflicht, eindeutig, max. 100 Zeichen (Regel R1).</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>Optional, z. B. „Sachbearbeiter“, max. 100 Zeichen.</summary>
    public string? Position { get; set; }

    /// <summary>Erster Arbeitstag; in der Datenbank als Text dd-MM-yyyy gespeichert.</summary>
    public DateOnly Eintrittsdatum { get; set; }

    /// <summary>Fremdschlüssel auf die Abteilung (Pflicht).</summary>
    public int AbteilungId { get; set; }

    /// <summary>
    /// Navigationseigenschaft zur Abteilung. EF Core füllt sie nur, wenn sie mit Include geladen wird;
    /// "null!" sagt dem Compiler, dass sie beim Lesen aus der Datenbank gesetzt ist.
    /// </summary>
    public Abteilung Abteilung { get; set; } = null!;

    /// <summary>Navigationseigenschaft: alle Urlaubsanträge dieses Mitarbeiters (1:n).</summary>
    public List<Urlaubsantrag> Urlaubsantraege { get; set; } = [];
}
