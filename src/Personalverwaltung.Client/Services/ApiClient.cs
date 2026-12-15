using System.Globalization;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Authentication;
using System.Text.Json;
using Personalverwaltung.Shared.Dtos;
using Personalverwaltung.Shared.Enums;
using Personalverwaltung.Shared.Json;

namespace Personalverwaltung.Client.Services;

/// <summary>
/// Spricht per HTTP mit der Web-API (Kapitel 8). Die Basis-URL kommt aus appsettings.json
/// (siehe App.xaml.cs); alle Routen werden relativ dazu angegeben, z. B. "api/abteilungen".
/// </summary>
/// <remarks>
/// Es gibt nur einen ApiClient und damit nur einen HttpClient für die ganze Laufzeit des Programms.
/// Das ist die empfohlene Verwendung: Ein HttpClient pro Aufruf würde jedes Mal eine neue
/// Verbindung aufbauen.
/// </remarks>
public class ApiClient : IApiClient
{
    // Dieselben JSON-Einstellungen wie in der API:
    // - JsonSerializerDefaults.Web: Eigenschaften in camelCase ("vorname"), Groß-/Kleinschreibung beim Lesen egal.
    // - DateOnlyJsonConverter aus Shared: Datumswerte als dd-MM-yyyy (z. B. "21-12-2026").
    //   Ohne ihn würde der Client yyyy-MM-dd senden, und die API würde mit 400 antworten.
    // Den Status (UrlaubsStatus) schreibt das Attribut am Enum ohnehin als Text.
    private static readonly JsonSerializerOptions JsonOptionen = new(JsonSerializerDefaults.Web)
    {
        Converters = { new DateOnlyJsonConverter() }
    };

    private readonly HttpClient _http;

    /// <param name="basisUrl">Adresse der API, z. B. https://localhost:7001/ (mit / am Ende).</param>
    public ApiClient(Uri basisUrl)
    {
        _http = new HttpClient
        {
            BaseAddress = basisUrl,
            // Standard wären 100 Sekunden. Die API läuft lokal und antwortet sofort;
            // reagiert sie 10 Sekunden lang nicht, soll der Benutzer nicht länger warten.
            Timeout = TimeSpan.FromSeconds(10)
        };
    }

    // ---------- Abteilungen ----------

    public Task<List<AbteilungDto>> GetAbteilungenAsync() =>
        GetAsync<List<AbteilungDto>>("api/abteilungen");

    public Task<AbteilungDto> GetAbteilungByIdAsync(int id) =>
        GetAsync<AbteilungDto>($"api/abteilungen/{id}");

    public Task<AbteilungDto> CreateAbteilungAsync(AbteilungSpeichernDto dto) =>
        PostAsync<AbteilungDto>("api/abteilungen", dto);

    public Task UpdateAbteilungAsync(int id, AbteilungSpeichernDto dto) =>
        PutAsync($"api/abteilungen/{id}", dto);

    public Task DeleteAbteilungAsync(int id) =>
        DeleteAsync($"api/abteilungen/{id}");

    // ---------- Mitarbeiter ----------

    public Task<List<MitarbeiterDto>> GetMitarbeiterAsync(string? suche = null, int? abteilungId = null)
    {
        // Nur gesetzte Filter kommen in die URL, z. B. "api/mitarbeiter?suche=M%C3%BCller&abteilungId=2".
        var parameter = new List<string>();
        if (!string.IsNullOrWhiteSpace(suche))
        {
            // EscapeDataString kodiert Leerzeichen, Umlaute, & usw., damit die URL gültig bleibt.
            parameter.Add("suche=" + Uri.EscapeDataString(suche));
        }
        if (abteilungId is not null)
        {
            parameter.Add("abteilungId=" + abteilungId.Value.ToString(CultureInfo.InvariantCulture));
        }

        return GetAsync<List<MitarbeiterDto>>(MitParametern("api/mitarbeiter", parameter));
    }

    public Task<MitarbeiterDto> GetMitarbeiterByIdAsync(int id) =>
        GetAsync<MitarbeiterDto>($"api/mitarbeiter/{id}");

    public Task<MitarbeiterDto> CreateMitarbeiterAsync(MitarbeiterSpeichernDto dto) =>
        PostAsync<MitarbeiterDto>("api/mitarbeiter", dto);

    public Task UpdateMitarbeiterAsync(int id, MitarbeiterSpeichernDto dto) =>
        PutAsync($"api/mitarbeiter/{id}", dto);

    public Task DeleteMitarbeiterAsync(int id) =>
        DeleteAsync($"api/mitarbeiter/{id}");

    // ---------- Urlaubsanträge ----------

    public Task<List<UrlaubsantragDto>> GetUrlaubsantraegeAsync(int? mitarbeiterId = null, UrlaubsStatus? status = null)
    {
        var parameter = new List<string>();
        if (mitarbeiterId is not null)
        {
            parameter.Add("mitarbeiterId=" + mitarbeiterId.Value.ToString(CultureInfo.InvariantCulture));
        }
        if (status is not null)
        {
            // Der Status als Text wie im JSON, z. B. "status=Beantragt" (nicht als Zahl).
            parameter.Add("status=" + status.Value);
        }

        return GetAsync<List<UrlaubsantragDto>>(MitParametern("api/urlaubsantraege", parameter));
    }

    public Task<UrlaubsantragDto> GetUrlaubsantragByIdAsync(int id) =>
        GetAsync<UrlaubsantragDto>($"api/urlaubsantraege/{id}");

    public Task<UrlaubsantragDto> CreateUrlaubsantragAsync(UrlaubsantragErstellenDto dto) =>
        PostAsync<UrlaubsantragDto>("api/urlaubsantraege", dto);

    public Task UpdateUrlaubsantragAsync(int id, UrlaubsantragAendernDto dto) =>
        PutAsync($"api/urlaubsantraege/{id}", dto);

    public Task GenehmigenAsync(int id) =>
        PutAsync($"api/urlaubsantraege/{id}/genehmigen", dto: null);

    public Task AblehnenAsync(int id) =>
        PutAsync($"api/urlaubsantraege/{id}/ablehnen", dto: null);

    public Task DeleteUrlaubsantragAsync(int id) =>
        DeleteAsync($"api/urlaubsantraege/{id}");

    // ---------- Hilfsmethoden für die vier HTTP-Methoden ----------

    // GET: Antwort (200) als Objekt vom Typ T lesen.
    private async Task<T> GetAsync<T>(string url)
    {
        using var antwort = await SendenAsync(() => _http.GetAsync(url));
        return await InhaltLesenAsync<T>(antwort);
    }

    // POST: dto als JSON senden, Antwort (201 mit dem neuen Datensatz) als T lesen.
    // dto ist vom Typ object; System.Text.Json schreibt dann alle Eigenschaften des tatsächlichen Typs.
    private async Task<T> PostAsync<T>(string url, object dto)
    {
        using var antwort = await SendenAsync(() => _http.PostAsJsonAsync(url, dto, JsonOptionen));
        return await InhaltLesenAsync<T>(antwort);
    }

    // PUT: dto als JSON senden; die Antwort (204) hat keinen Inhalt.
    // Genehmigen und Ablehnen schicken keinen Inhalt (dto = null).
    private async Task PutAsync(string url, object? dto)
    {
        using var antwort = await SendenAsync(() => dto is null
            ? _http.PutAsync(url, content: null)
            : _http.PutAsJsonAsync(url, dto, JsonOptionen));
    }

    // DELETE: die Antwort (204) hat keinen Inhalt.
    private async Task DeleteAsync(string url)
    {
        using var antwort = await SendenAsync(() => _http.DeleteAsync(url));
    }

    // Hängt die Filter als Abfrageteil an die Route an, z. B. "api/urlaubsantraege?status=Beantragt".
    private static string MitParametern(string route, List<string> parameter) =>
        parameter.Count == 0 ? route : route + "?" + string.Join("&", parameter);

    /// <summary>
    /// Führt die Anfrage aus und gibt die Antwort nur zurück, wenn sie erfolgreich war (2xx).
    /// Alle anderen Fälle werden hier an einer Stelle in eine <see cref="ApiException"/> übersetzt.
    /// </summary>
    private async Task<HttpResponseMessage> SendenAsync(Func<Task<HttpResponseMessage>> anfrage)
    {
        HttpResponseMessage antwort;
        try
        {
            antwort = await anfrage();
        }
        catch (HttpRequestException ex)
        {
            // Keine Antwort bekommen, z. B. weil die API nicht gestartet ist.
            throw NichtErreichbar(ex);
        }
        catch (TaskCanceledException ex)
        {
            // Wir brechen selbst nie ab; TaskCanceledException heißt hier: Timeout (10 s) abgelaufen.
            throw new ApiException(
                $"Die API unter {_http.BaseAddress} antwortet nicht (Zeitüberschreitung). Bitte später erneut versuchen.",
                innereException: ex);
        }

        if (antwort.IsSuccessStatusCode)
        {
            return antwort;
        }

        // Fehlerantwort (4xx/5xx): Meldung lesen, Antwort freigeben, Exception werfen.
        using (antwort)
        {
            throw await FehlerAusAntwortAsync(antwort);
        }
    }

    // Meldung für den Fall, dass gar keine Antwort kam.
    private ApiException NichtErreichbar(HttpRequestException ex)
    {
        // Sonderfall HTTPS: Die API läuft, aber ihr Entwicklerzertifikat ist auf diesem Rechner
        // nicht als vertrauenswürdig eingetragen.
        if (ex.InnerException is AuthenticationException)
        {
            return new ApiException(
                $"Die sichere Verbindung zur API unter {_http.BaseAddress} ist fehlgeschlagen. " +
                "Das HTTPS-Zertifikat wird nicht vertraut (Abhilfe: dotnet dev-certs https --trust).",
                innereException: ex);
        }

        return new ApiException(
            $"Die API unter {_http.BaseAddress} ist nicht erreichbar. Bitte prüfen, ob sie gestartet ist.",
            innereException: ex);
    }

    // Liest den Inhalt einer erfolgreichen Antwort als Objekt vom Typ T.
    private static async Task<T> InhaltLesenAsync<T>(HttpResponseMessage antwort)
    {
        try
        {
            var inhalt = await antwort.Content.ReadFromJsonAsync<T>(JsonOptionen);
            return inhalt ?? throw new ApiException("Die API hat eine leere Antwort geliefert.", (int)antwort.StatusCode);
        }
        catch (JsonException ex)
        {
            // Sollte nicht vorkommen, wenn API und Client dieselben DTOs verwenden.
            throw new ApiException("Die Antwort der API konnte nicht gelesen werden.", (int)antwort.StatusCode, innereException: ex);
        }
    }

    /// <summary>
    /// Baut aus einer Fehlerantwort der API eine <see cref="ApiException"/>.
    /// Die API antwortet mit ProblemDetails (Kapitel 8.1), z. B. bei 409:
    /// <c>{ "title": "Konflikt", "status": 409, "detail": "Die E-Mail ... ist bereits vergeben." }</c>
    /// und bei 400 zusätzlich mit den Feldfehlern unter "errors".
    /// </summary>
    private static async Task<ApiException> FehlerAusAntwortAsync(HttpResponseMessage antwort)
    {
        var statusCode = (int)antwort.StatusCode;

        ProblemAntwort? problem = null;
        try
        {
            problem = await antwort.Content.ReadFromJsonAsync<ProblemAntwort>(JsonOptionen);
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or NotSupportedException)
        {
            // Kein ProblemDetails im Inhalt (z. B. leer, eine HTML-Fehlerseite oder ein unbekannter Zeichensatz):
            // dann bleibt problem null, und unten greift die allgemeine Meldung.
        }

        var feldfehler = problem?.Errors ?? new Dictionary<string, string[]>();

        string meldung;
        if (statusCode == 404 && antwort.RequestMessage?.Method != HttpMethod.Post)
        {
            // 404 beim Ändern, Löschen, Genehmigen oder Ablehnen: Der Datensatz wurde inzwischen
            // gelöscht (z. B. von einem anderen Benutzer). Der Text der API
            // ("Es gibt keinen Urlaubsantrag mit der Id 7.") hilft dem Benutzer nicht,
            // deshalb eine einheitliche Meldung mit dem nächsten Schritt.
            // Bei POST (z. B. Urlaubsantrag für einen gelöschten Mitarbeiter) bleibt der Text der API,
            // weil er sagt, welcher Datensatz fehlt.
            meldung = "Der Datensatz existiert nicht mehr. Bitte die Liste neu laden.";
        }
        else if (feldfehler.Count > 0)
        {
            // 400 mit Feldfehlern: alle Meldungen untereinander, z. B.
            // "Der Nachname ist ein Pflichtfeld." und "Die E-Mail hat kein gültiges Format.".
            // Der englische Titel ("One or more validation errors occurred.") wird nicht verwendet.
            meldung = string.Join(Environment.NewLine, feldfehler.Values.SelectMany(m => m).Distinct());
        }
        else if (!string.IsNullOrWhiteSpace(problem?.Detail))
        {
            // 409 (und alle übrigen Fehler): Der deutsche Text der API steht in "detail".
            meldung = problem.Detail;
        }
        else
        {
            meldung = statusCode >= 500
                ? $"Auf dem Server ist ein Fehler aufgetreten (Statuscode {statusCode})."
                : $"Die API hat die Anfrage abgelehnt (Statuscode {statusCode}).";
        }

        return new ApiException(meldung, statusCode, feldfehler);
    }

    /// <summary>
    /// Die Teile einer ProblemDetails-Antwort, die der Client braucht. Eine eigene kleine Klasse,
    /// weil die Klasse ProblemDetails aus ASP.NET Core im Client nicht zur Verfügung steht.
    /// </summary>
    private class ProblemAntwort
    {
        public string? Detail { get; set; }

        /// <summary>Nur bei 400: Feldname → Fehlermeldungen.</summary>
        public Dictionary<string, string[]>? Errors { get; set; }
    }
}
