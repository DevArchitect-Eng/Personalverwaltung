using Personalverwaltung.Shared.Dtos;

namespace Personalverwaltung.Api.Services;

/// <summary>
/// Fachlogik für Mitarbeiter (US-01 bis US-04, US-06). Der Controller ruft nur diese Methoden auf.
/// Jeder gelieferte Mitarbeiter enthält seinen berechneten Resturlaub (R7).
/// "Nicht gefunden" wird über den Rückgabewert gemeldet (null bzw. false),
/// eine doppelte E-Mail (R1) über eine <see cref="KonfliktException"/> und eine unbekannte
/// Abteilung über eine <see cref="EingabeFehlerException"/>.
/// </summary>
public interface IMitarbeiterService
{
    /// <summary>
    /// Mitarbeiter nach Nachname, dann Vorname sortiert. Beide Filter sind optional und kombinierbar:
    /// <paramref name="suche"/> ist ein Teiltext in Vor- oder Nachname (Groß-/Kleinschreibung egal),
    /// <paramref name="abteilungId"/> beschränkt auf eine Abteilung.
    /// </summary>
    Task<List<MitarbeiterDto>> GetAllAsync(string? suche, int? abteilungId);

    /// <summary>Ein Mitarbeiter, oder null, wenn es die Id nicht gibt.</summary>
    Task<MitarbeiterDto?> GetByIdAsync(int id);

    /// <summary>
    /// Legt einen Mitarbeiter an. Wirft KonfliktException, wenn die E-Mail schon vergeben ist (R1),
    /// und EingabeFehlerException, wenn es die Abteilung nicht gibt.
    /// </summary>
    Task<MitarbeiterDto> CreateAsync(MitarbeiterSpeichernDto dto);

    /// <summary>
    /// Ändert einen Mitarbeiter. Gibt false zurück, wenn es die Id nicht gibt.
    /// Wirft KonfliktException, wenn die E-Mail einem anderen Mitarbeiter gehört (R1) oder die
    /// Urlaubstage unter die schon genehmigten Tage gesenkt werden (R7),
    /// und EingabeFehlerException, wenn es die Abteilung nicht gibt.
    /// </summary>
    Task<bool> UpdateAsync(int id, MitarbeiterSpeichernDto dto);

    /// <summary>
    /// Löscht einen Mitarbeiter samt seiner Urlaubsanträge (R3, CASCADE).
    /// Gibt false zurück, wenn es die Id nicht gibt.
    /// </summary>
    Task<bool> DeleteAsync(int id);
}
