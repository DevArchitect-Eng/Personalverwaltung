namespace Personalverwaltung.Api.Services;

/// <summary>
/// Wird von einem Service geworfen, wenn eine Eingabe fachlich ungültig ist und zu einem
/// bestimmten Feld gehört (z. B. eine AbteilungId, die es nicht gibt). Der Controller setzt sie in
/// HTTP 400 um, mit dem Feldnamen im ProblemDetails (errors.AbteilungId), genau wie bei den
/// DataAnnotations der DTOs.
/// </summary>
public class EingabeFehlerException(string feld, string meldung) : Exception(meldung)
{
    /// <summary>Name des Feldes im DTO, z. B. "AbteilungId".</summary>
    public string Feld { get; } = feld;
}
