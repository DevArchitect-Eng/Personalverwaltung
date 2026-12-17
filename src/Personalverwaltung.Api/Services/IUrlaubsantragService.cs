using Personalverwaltung.Shared.Dtos;
using Personalverwaltung.Shared.Enums;

namespace Personalverwaltung.Api.Services;

/// <summary>
/// Fachlogik für Urlaubsanträge (US-07, Regeln R4 bis R7). Der Controller ruft nur diese Methoden auf.
/// "Nicht gefunden" wird über den Rückgabewert gemeldet (null bzw. false),
/// Enddatum vor Startdatum (R4) über eine <see cref="EingabeFehlerException"/>,
/// Überschneidung (R5), falscher Status (R6) und zu wenig Resturlaub (R7) über eine <see cref="KonfliktException"/>.
/// </summary>
public interface IUrlaubsantragService
{
    /// <summary>
    /// Anträge nach Startdatum sortiert, mit Mitarbeitername und Werktagen.
    /// Beide Filter sind optional und kombinierbar.
    /// </summary>
    Task<List<UrlaubsantragDto>> GetAllAsync(int? mitarbeiterId, UrlaubsStatus? status);

    /// <summary>Ein Antrag, oder null, wenn es die Id nicht gibt.</summary>
    Task<UrlaubsantragDto?> GetByIdAsync(int id);

    /// <summary>
    /// Erfasst einen Antrag im Status Beantragt. Gibt null zurück, wenn es den Mitarbeiter nicht gibt.
    /// Wirft EingabeFehlerException bei Enddatum vor Startdatum (R4) und
    /// KonfliktException bei einer Überschneidung (R5) oder zu wenig Resturlaub (R7).
    /// </summary>
    Task<UrlaubsantragDto?> CreateAsync(UrlaubsantragErstellenDto dto);

    /// <summary>
    /// Ändert Zeitraum und Kommentar. Gibt false zurück, wenn es die Id nicht gibt.
    /// Wirft KonfliktException, wenn der Antrag nicht mehr Beantragt ist (R6), sich überschneidet (R5)
    /// oder der Resturlaub nicht reicht (R7),
    /// und EingabeFehlerException bei Enddatum vor Startdatum (R4).
    /// </summary>
    Task<bool> UpdateAsync(int id, UrlaubsantragAendernDto dto);

    /// <summary>
    /// Genehmigt einen Antrag. Gibt false zurück, wenn es die Id nicht gibt; KonfliktException, wenn er nicht
    /// Beantragt ist (R6) oder der Resturlaub nicht mehr reicht (R7). Dann bleibt der Status unverändert.
    /// </summary>
    Task<bool> GenehmigenAsync(int id);

    /// <summary>Lehnt einen Antrag ab. Gibt false zurück, wenn es die Id nicht gibt; KonfliktException, wenn er nicht Beantragt ist (R6).</summary>
    Task<bool> AblehnenAsync(int id);

    /// <summary>Löscht einen Antrag in jedem Status. Gibt false zurück, wenn es die Id nicht gibt.</summary>
    Task<bool> DeleteAsync(int id);
}
