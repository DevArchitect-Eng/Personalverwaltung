using Personalverwaltung.Shared.Dtos;

namespace Personalverwaltung.Api.Services;

/// <summary>
/// Fachlogik für Abteilungen (US-05). Der Controller ruft nur diese Methoden auf.
/// "Nicht gefunden" wird über den Rückgabewert gemeldet (null bzw. false),
/// Regelverstöße (R1, R2) über eine <see cref="KonfliktException"/>.
/// </summary>
public interface IAbteilungService
{
    /// <summary>Alle Abteilungen nach Name sortiert, mit Anzahl der Mitarbeiter.</summary>
    Task<List<AbteilungDto>> GetAllAsync();

    /// <summary>Eine Abteilung, oder null, wenn es die Id nicht gibt.</summary>
    Task<AbteilungDto?> GetByIdAsync(int id);

    /// <summary>Legt eine Abteilung an. Wirft KonfliktException, wenn der Name schon vergeben ist (R1).</summary>
    Task<AbteilungDto> CreateAsync(AbteilungSpeichernDto dto);

    /// <summary>
    /// Benennt eine Abteilung um. Gibt false zurück, wenn es die Id nicht gibt.
    /// Wirft KonfliktException, wenn der neue Name einer anderen Abteilung gehört (R1).
    /// </summary>
    Task<bool> UpdateAsync(int id, AbteilungSpeichernDto dto);

    /// <summary>
    /// Löscht eine Abteilung. Gibt false zurück, wenn es die Id nicht gibt.
    /// Wirft KonfliktException, wenn noch Mitarbeiter zugeordnet sind (R2).
    /// </summary>
    Task<bool> DeleteAsync(int id);
}
