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

    public int AbteilungId { get; set; }

    /// <summary>Name der Abteilung, damit der Client ihn ohne zweite Abfrage anzeigen kann.</summary>
    public string AbteilungName { get; set; } = string.Empty;
}
