namespace Personalverwaltung.Client.Services;

/// <summary>
/// Fehler bei einem Aufruf der API, mit einer deutschen Meldung für die Statuszeile.
/// Der <see cref="ApiClient"/> wirft nur diese eine Exception; ein ViewModel braucht deshalb nur
/// <c>catch (ApiException ex)</c> und kann <c>ex.Message</c> direkt anzeigen.
/// </summary>
/// <remarks>
/// Zwei Fälle:
/// <list type="bullet">
/// <item>Die API hat mit einem Fehlercode geantwortet (z. B. 409): <see cref="StatusCode"/> ist gesetzt,
/// die Meldung kommt aus der ProblemDetails-Antwort der API.</item>
/// <item>Die API war nicht erreichbar (z. B. nicht gestartet): <see cref="StatusCode"/> ist <c>null</c>.</item>
/// </list>
/// </remarks>
public class ApiException : Exception
{
    public ApiException(string meldung, int? statusCode = null,
        IReadOnlyDictionary<string, string[]>? feldfehler = null, Exception? innereException = null)
        : base(meldung, innereException)
    {
        StatusCode = statusCode;
        Feldfehler = feldfehler ?? new Dictionary<string, string[]>();
    }

    /// <summary>HTTP-Statuscode der Antwort (z. B. 400, 404, 409) oder <c>null</c>, wenn die API nicht erreichbar war.</summary>
    public int? StatusCode { get; }

    /// <summary>
    /// Nur bei 400: Feldname → Fehlermeldungen, z. B. "Nachname" → "Der Nachname ist ein Pflichtfeld.".
    /// Damit kann die Oberfläche einen Fehler beim passenden Eingabefeld anzeigen. Sonst leer.
    /// </summary>
    public IReadOnlyDictionary<string, string[]> Feldfehler { get; }
}
