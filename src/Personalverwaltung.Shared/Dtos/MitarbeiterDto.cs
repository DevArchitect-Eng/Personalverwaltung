namespace Personalverwaltung.Shared.Dtos;

/// <summary>
/// Mitarbeiter, wie die API ihn zurückgibt (GET /api/mitarbeiter).
/// </summary>
public class MitarbeiterDto
{
    public int Id { get; set; }

    public string Vorname { get; set; } = string.Empty;

    public string Nachname { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string? Position { get; set; }

    public DateOnly Eintrittsdatum { get; set; }

    /// <summary>Urlaubstage, die dem Mitarbeiter insgesamt zustehen.</summary>
    public int Urlaubstage { get; set; }

    /// <summary>
    /// Noch verfügbare Urlaubstage: Urlaubstage minus Werktage aller genehmigten Anträge (R7).
    /// Wird von der API berechnet und nicht gespeichert.
    /// </summary>
    public int Resturlaub { get; set; }

    public int AbteilungId { get; set; }

    /// <summary>Name der Abteilung, damit der Client ihn ohne zweite Abfrage anzeigen kann.</summary>
    public string AbteilungName { get; set; } = string.Empty;
}
