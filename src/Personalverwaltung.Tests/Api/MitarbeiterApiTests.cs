using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Personalverwaltung.Shared.Dtos;

namespace Personalverwaltung.Tests.Api;

/// <summary>
/// Integrationstests für /api/mitarbeiter (US-02, US-03, Testfälle aus Kapitel 11.2):
/// echte HTTP-Anfragen an die API, mit eigener In-Memory-Datenbank (siehe ApiFactory).
/// </summary>
public sealed class MitarbeiterApiTests : IDisposable
{
    private readonly ApiFactory _factory = new();
    private readonly HttpClient _client;

    public MitarbeiterApiTests()
    {
        _client = _factory.CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private static MitarbeiterSpeichernDto GueltigeEingabe() => new()
    {
        Vorname = "Eva",
        Nachname = "Neumann",
        Email = "eva.neumann@firma.de",
        Position = "Praktikantin",
        Eintrittsdatum = new DateOnly(2026, 12, 1),
        Urlaubstage = 30,
        AbteilungId = 1
    };

    // Liest aus dem ProblemDetails-JSON die Fehlermeldungen zu einem Feld ("errors.<Feld>").
    private static async Task<string[]> FehlerBeimFeld(HttpResponseMessage antwort, string feld)
    {
        using var json = JsonDocument.Parse(await antwort.Content.ReadAsStringAsync());
        Assert.True(json.RootElement.TryGetProperty("errors", out var errors), "Die Antwort enthält kein 'errors'.");
        Assert.True(errors.TryGetProperty(feld, out var meldungen), $"Kein Fehler beim Feld '{feld}'.");
        return meldungen.EnumerateArray().Select(m => m.GetString()!).ToArray();
    }

    [Fact]
    public async Task TF02_MitarbeiterOhneNachname_Liefert400MitFehlerBeimFeldNachname()
    {
        var dto = GueltigeEingabe();
        dto.Nachname = "";

        var antwort = await _client.PostAsJsonAsync("/api/mitarbeiter", dto, ApiJson.Optionen);

        Assert.Equal(HttpStatusCode.BadRequest, antwort.StatusCode);
        await FehlerBeimFeld(antwort, "Nachname");
    }

    [Fact]
    public async Task TF03_MitarbeiterMitEmailAbc_Liefert400MitFehlerBeimFeldEmail()
    {
        var dto = GueltigeEingabe();
        dto.Email = "abc";

        var antwort = await _client.PostAsJsonAsync("/api/mitarbeiter", dto, ApiJson.Optionen);

        Assert.Equal(HttpStatusCode.BadRequest, antwort.StatusCode);
        await FehlerBeimFeld(antwort, "Email");
    }

    [Fact]
    public async Task TF27_MitarbeiterOhneUrlaubstage_Liefert400MitFehlerBeimFeldUrlaubstage()
    {
        var dto = GueltigeEingabe();
        dto.Urlaubstage = null;

        var antwort = await _client.PostAsJsonAsync("/api/mitarbeiter", dto, ApiJson.Optionen);

        Assert.Equal(HttpStatusCode.BadRequest, antwort.StatusCode);
        Assert.Contains("Die Urlaubstage sind ein Pflichtfeld.", await FehlerBeimFeld(antwort, "Urlaubstage"));
    }

    [Fact]
    public async Task UrlaubstageUeber100_Liefert400MitFehlerBeimFeldUrlaubstage()
    {
        var dto = GueltigeEingabe();
        dto.Urlaubstage = 101;

        var antwort = await _client.PostAsJsonAsync("/api/mitarbeiter", dto, ApiJson.Optionen);

        Assert.Equal(HttpStatusCode.BadRequest, antwort.StatusCode);
        Assert.Contains("Die Urlaubstage müssen zwischen 0 und 100 liegen.", await FehlerBeimFeld(antwort, "Urlaubstage"));
    }

    [Fact]
    public async Task MitarbeiterLesen_LiefertUrlaubstageUndResturlaub()
    {
        // Mitarbeiter 1 (Seed) hat 30 Urlaubstage und noch keine Anträge.
        var mitarbeiter = await _client.GetFromJsonAsync<MitarbeiterDto>("/api/mitarbeiter/1", ApiJson.Optionen);

        Assert.Equal(30, mitarbeiter!.Urlaubstage);
        Assert.Equal(30, mitarbeiter.Resturlaub);
    }

    [Fact]
    public async Task TF05_MitarbeiterAendern_Liefert204UndNeuePositionBeimLesen()
    {
        // Mitarbeiter 1 (Anna Schmidt, Seed) ändern: nur die Position ist neu.
        var dto = GueltigeEingabe();
        dto.Vorname = "Anna";
        dto.Nachname = "Schmidt";
        dto.Email = "anna.schmidt@firma.de";
        dto.Position = "Geschäftsführerin";

        var aendern = await _client.PutAsJsonAsync("/api/mitarbeiter/1", dto, ApiJson.Optionen);

        Assert.Equal(HttpStatusCode.NoContent, aendern.StatusCode);
        var gelesen = await _client.GetFromJsonAsync<MitarbeiterDto>("/api/mitarbeiter/1", ApiJson.Optionen);
        Assert.Equal("Geschäftsführerin", gelesen!.Position);
    }

    [Fact]
    public async Task Anlegen_Liefert201MitLocationHeader()
    {
        var antwort = await _client.PostAsJsonAsync("/api/mitarbeiter", GueltigeEingabe(), ApiJson.Optionen);

        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);
        var neu = await antwort.Content.ReadFromJsonAsync<MitarbeiterDto>(ApiJson.Optionen);
        Assert.EndsWith($"/api/mitarbeiter/{neu!.Id}", antwort.Headers.Location!.ToString());
    }

    [Fact]
    public async Task DoppelteEmail_Liefert409()
    {
        var dto = GueltigeEingabe();
        dto.Email = "anna.schmidt@firma.de";

        var antwort = await _client.PostAsJsonAsync("/api/mitarbeiter", dto, ApiJson.Optionen);

        Assert.Equal(HttpStatusCode.Conflict, antwort.StatusCode);
    }

    [Fact]
    public async Task UnbekannteAbteilung_Liefert400MitFehlerBeimFeldAbteilungId()
    {
        var dto = GueltigeEingabe();
        dto.AbteilungId = 999;

        var antwort = await _client.PostAsJsonAsync("/api/mitarbeiter", dto, ApiJson.Optionen);

        Assert.Equal(HttpStatusCode.BadRequest, antwort.StatusCode);
        await FehlerBeimFeld(antwort, "AbteilungId");
    }

    [Fact]
    public async Task UnbekannteId_Liefert404BeiLesenAendernUndLoeschen()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync("/api/mitarbeiter/999")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.PutAsJsonAsync("/api/mitarbeiter/999", GueltigeEingabe(), ApiJson.Optionen)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.DeleteAsync("/api/mitarbeiter/999")).StatusCode);
    }

    [Fact]
    public async Task Liste_MitSucheUndAbteilungsfilter_Liefert200()
    {
        var alle = await _client.GetFromJsonAsync<List<MitarbeiterDto>>("/api/mitarbeiter", ApiJson.Optionen);
        Assert.Equal(10, alle!.Count);

        var gefiltert = await _client.GetFromJsonAsync<List<MitarbeiterDto>>("/api/mitarbeiter?suche=m%C3%BCl&abteilungId=1", ApiJson.Optionen);
        Assert.Equal("Müller", Assert.Single(gefiltert!).Nachname);
    }

    [Fact]
    public async Task Loeschen_Liefert204UndDanach404()
    {
        var loeschen = await _client.DeleteAsync("/api/mitarbeiter/1");

        Assert.Equal(HttpStatusCode.NoContent, loeschen.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync("/api/mitarbeiter/1")).StatusCode);
    }
}
