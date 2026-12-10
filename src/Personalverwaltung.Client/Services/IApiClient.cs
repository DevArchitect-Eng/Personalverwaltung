using Personalverwaltung.Shared.Dtos;
using Personalverwaltung.Shared.Enums;

namespace Personalverwaltung.Client.Services;

/// <summary>
/// Zugriff des Clients auf die Web-API: je eine Methode pro Endpunkt aus Kapitel 8.2.
/// Die ViewModels kennen nur dieses Interface, nicht HttpClient und keine URLs (Kapitel 7.2).
/// </summary>
/// <remarks>
/// Jede Methode wirft bei einem Fehler eine <see cref="ApiException"/> mit deutscher Meldung:
/// bei einer Fehlerantwort der API (400, 404, 409, ...) ebenso wie bei nicht erreichbarer API.
/// </remarks>
public interface IApiClient
{
    // ---------- Abteilungen: /api/abteilungen ----------

    /// <summary>GET /api/abteilungen – alle Abteilungen inkl. Anzahl Mitarbeiter.</summary>
    Task<List<AbteilungDto>> GetAbteilungenAsync();

    /// <summary>GET /api/abteilungen/{id} – eine Abteilung.</summary>
    Task<AbteilungDto> GetAbteilungByIdAsync(int id);

    /// <summary>POST /api/abteilungen – legt eine Abteilung an und gibt sie mit neuer Id zurück.</summary>
    Task<AbteilungDto> CreateAbteilungAsync(AbteilungSpeichernDto dto);

    /// <summary>PUT /api/abteilungen/{id} – benennt eine Abteilung um.</summary>
    Task UpdateAbteilungAsync(int id, AbteilungSpeichernDto dto);

    /// <summary>DELETE /api/abteilungen/{id} – löscht eine Abteilung (nur ohne Mitarbeiter, sonst 409).</summary>
    Task DeleteAbteilungAsync(int id);

    // ---------- Mitarbeiter: /api/mitarbeiter ----------

    /// <summary>GET /api/mitarbeiter?suche=&amp;abteilungId= – Mitarbeiterliste; null bedeutet „nicht filtern“.</summary>
    Task<List<MitarbeiterDto>> GetMitarbeiterAsync(string? suche = null, int? abteilungId = null);

    /// <summary>GET /api/mitarbeiter/{id} – ein Mitarbeiter.</summary>
    Task<MitarbeiterDto> GetMitarbeiterByIdAsync(int id);

    /// <summary>POST /api/mitarbeiter – legt einen Mitarbeiter an und gibt ihn mit neuer Id zurück.</summary>
    Task<MitarbeiterDto> CreateMitarbeiterAsync(MitarbeiterSpeichernDto dto);

    /// <summary>PUT /api/mitarbeiter/{id} – ändert einen Mitarbeiter.</summary>
    Task UpdateMitarbeiterAsync(int id, MitarbeiterSpeichernDto dto);

    /// <summary>DELETE /api/mitarbeiter/{id} – löscht einen Mitarbeiter samt seiner Urlaubsanträge.</summary>
    Task DeleteMitarbeiterAsync(int id);

    // ---------- Urlaubsanträge: /api/urlaubsantraege ----------

    /// <summary>GET /api/urlaubsantraege?mitarbeiterId=&amp;status= – Anträge; null bedeutet „nicht filtern“.</summary>
    Task<List<UrlaubsantragDto>> GetUrlaubsantraegeAsync(int? mitarbeiterId = null, UrlaubsStatus? status = null);

    /// <summary>GET /api/urlaubsantraege/{id} – ein Antrag.</summary>
    Task<UrlaubsantragDto> GetUrlaubsantragByIdAsync(int id);

    /// <summary>POST /api/urlaubsantraege – erfasst einen Antrag im Status Beantragt und gibt ihn zurück.</summary>
    Task<UrlaubsantragDto> CreateUrlaubsantragAsync(UrlaubsantragErstellenDto dto);

    /// <summary>PUT /api/urlaubsantraege/{id} – ändert Zeitraum und Kommentar (nur im Status Beantragt).</summary>
    Task UpdateUrlaubsantragAsync(int id, UrlaubsantragAendernDto dto);

    /// <summary>PUT /api/urlaubsantraege/{id}/genehmigen – genehmigt einen beantragten Antrag.</summary>
    Task GenehmigenAsync(int id);

    /// <summary>PUT /api/urlaubsantraege/{id}/ablehnen – lehnt einen beantragten Antrag ab.</summary>
    Task AblehnenAsync(int id);

    /// <summary>DELETE /api/urlaubsantraege/{id} – löscht einen Antrag (in jedem Status erlaubt).</summary>
    Task DeleteUrlaubsantragAsync(int id);
}
