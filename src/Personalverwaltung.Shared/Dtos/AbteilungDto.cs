namespace Personalverwaltung.Shared.Dtos;

/// <summary>
/// Abteilung, wie die API sie zurückgibt (GET /api/abteilungen).
/// </summary>
public class AbteilungDto
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>Wird von der API berechnet; eine Abteilung mit Mitarbeitern kann nicht gelöscht werden.</summary>
    public int AnzahlMitarbeiter { get; set; }
}
