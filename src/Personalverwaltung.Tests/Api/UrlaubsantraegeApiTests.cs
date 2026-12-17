using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Personalverwaltung.Shared.Dtos;
using Personalverwaltung.Shared.Enums;

namespace Personalverwaltung.Tests.Api;

/// <summary>
/// Integrationstests für /api/urlaubsantraege (US-07, Kapitel 8.2): Prüfen, dass jeder Endpunkt
/// die Statuscodes aus der Spezifikation liefert. Die Regeln selbst testen die Unit-Tests
/// in UrlaubsantragServiceTests (TF-12 bis TF-16, TF-19 bis TF-21) und ResturlaubTests (R7, TF-22 bis TF-26, TF-29).
/// </summary>
public sealed class UrlaubsantraegeApiTests : IDisposable
{
    private readonly ApiFactory _factory = new();
    private readonly HttpClient _client;

    public UrlaubsantraegeApiTests()
    {
        _client = _factory.CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private static UrlaubsantragErstellenDto Eingabe(DateOnly start, DateOnly ende, int mitarbeiterId = 1) => new()
    {
        MitarbeiterId = mitarbeiterId,
        Startdatum = start,
        Enddatum = ende,
        Kommentar = "Sommerurlaub"
    };

    /// <summary>Erfasst einen Antrag über die API und gibt das Ergebnis zurück.</summary>
    private async Task<UrlaubsantragDto> Erfassen(DateOnly start, DateOnly ende)
    {
        var antwort = await _client.PostAsJsonAsync("/api/urlaubsantraege", Eingabe(start, ende), ApiJson.Optionen);
        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);
        return (await antwort.Content.ReadFromJsonAsync<UrlaubsantragDto>(ApiJson.Optionen))!;
    }

    // Liest aus dem ProblemDetails-JSON die Fehlermeldungen zu einem Feld ("errors.<Feld>").
    private static async Task<string[]> FehlerBeimFeld(HttpResponseMessage antwort, string feld)
    {
        using var json = JsonDocument.Parse(await antwort.Content.ReadAsStringAsync());
        Assert.True(json.RootElement.TryGetProperty("errors", out var errors), "Die Antwort enthält kein 'errors'.");
        Assert.True(errors.TryGetProperty(feld, out var meldungen), $"Kein Fehler beim Feld '{feld}'.");
        return meldungen.EnumerateArray().Select(m => m.GetString()!).ToArray();
    }

    [Fact]
    public async Task Erfassen_GueltigerAntrag_Liefert201MitLocationHeader()
    {
        var antwort = await _client.PostAsJsonAsync("/api/urlaubsantraege",
            Eingabe(new DateOnly(2027, 7, 5), new DateOnly(2027, 7, 9)), ApiJson.Optionen);

        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);
        var neu = (await antwort.Content.ReadFromJsonAsync<UrlaubsantragDto>(ApiJson.Optionen))!;
        Assert.Equal(UrlaubsStatus.Beantragt, neu.Status);
        Assert.Equal(5, neu.Werktage);

        // Der Location-Header zeigt auf GET /api/urlaubsantraege/{id}, und dort gibt es den Antrag.
        Assert.NotNull(antwort.Headers.Location);
        var einzeln = await _client.GetAsync(antwort.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, einzeln.StatusCode);
        Assert.Equal(neu.Id, (await einzeln.Content.ReadFromJsonAsync<UrlaubsantragDto>(ApiJson.Optionen))!.Id);
    }

    [Fact]
    public async Task Erfassen_EndeVorStart_Liefert400MitFehlerBeimFeldEnddatum()
    {
        var antwort = await _client.PostAsJsonAsync("/api/urlaubsantraege",
            Eingabe(new DateOnly(2027, 7, 9), new DateOnly(2027, 7, 5)), ApiJson.Optionen);

        Assert.Equal(HttpStatusCode.BadRequest, antwort.StatusCode);
        await FehlerBeimFeld(antwort, "Enddatum");
    }

    [Fact]
    public async Task Erfassen_UnbekannterMitarbeiter_Liefert404()
    {
        var antwort = await _client.PostAsJsonAsync("/api/urlaubsantraege",
            Eingabe(new DateOnly(2027, 7, 5), new DateOnly(2027, 7, 9), mitarbeiterId: 999), ApiJson.Optionen);

        Assert.Equal(HttpStatusCode.NotFound, antwort.StatusCode);
    }

    [Fact]
    public async Task Erfassen_Ueberschneidung_Liefert409()
    {
        await Erfassen(new DateOnly(2027, 7, 5), new DateOnly(2027, 7, 9));

        var antwort = await _client.PostAsJsonAsync("/api/urlaubsantraege",
            Eingabe(new DateOnly(2027, 7, 9), new DateOnly(2027, 7, 12)), ApiJson.Optionen);

        Assert.Equal(HttpStatusCode.Conflict, antwort.StatusCode);
    }

    [Fact]
    public async Task TF28_ZuWenigResturlaub_Liefert409AlsProblemDetails()
    {
        // Mitarbeiter 1 hat 30 Urlaubstage (Seed). 05.07.–16.08.2027 sind 6 Wochen und ein Montag = 31 Werktage.
        var antwort = await _client.PostAsJsonAsync("/api/urlaubsantraege",
            Eingabe(new DateOnly(2027, 7, 5), new DateOnly(2027, 8, 16)), ApiJson.Optionen);

        Assert.Equal(HttpStatusCode.Conflict, antwort.StatusCode);
        Assert.Equal("application/problem+json", antwort.Content.Headers.ContentType?.MediaType);
        using var json = JsonDocument.Parse(await antwort.Content.ReadAsStringAsync());
        Assert.Equal(409, json.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("Konflikt", json.RootElement.GetProperty("title").GetString());
        Assert.Equal("Nicht genug Urlaubstage: 30 verfügbar, 31 beantragt.",
            json.RootElement.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Genehmigen_ResturlaubSinkt_BeimLesenDesMitarbeiters()
    {
        var antrag = await Erfassen(new DateOnly(2027, 7, 5), new DateOnly(2027, 7, 9));

        var antwort = await _client.PutAsync($"/api/urlaubsantraege/{antrag.Id}/genehmigen", null);

        Assert.Equal(HttpStatusCode.NoContent, antwort.StatusCode);
        var mitarbeiter = await _client.GetFromJsonAsync<MitarbeiterDto>("/api/mitarbeiter/1", ApiJson.Optionen);
        Assert.Equal(25, mitarbeiter!.Resturlaub);
    }

    [Fact]
    public async Task Liste_MitStatusfilterAlsText_Liefert200()
    {
        var antrag = await Erfassen(new DateOnly(2027, 7, 5), new DateOnly(2027, 7, 9));
        await _client.PutAsync($"/api/urlaubsantraege/{antrag.Id}/genehmigen", null);
        await Erfassen(new DateOnly(2027, 8, 2), new DateOnly(2027, 8, 6));

        var antwort = await _client.GetAsync("/api/urlaubsantraege?mitarbeiterId=1&status=Genehmigt");

        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        var liste = (await antwort.Content.ReadFromJsonAsync<List<UrlaubsantragDto>>(ApiJson.Optionen))!;
        Assert.Equal(antrag.Id, Assert.Single(liste).Id);
        Assert.Equal("Anna Schmidt", liste[0].MitarbeiterName);
    }

    [Fact]
    public async Task Liste_UngueltigerStatusAlsZahl_Liefert400()
    {
        var antwort = await _client.GetAsync("/api/urlaubsantraege?status=7");

        Assert.Equal(HttpStatusCode.BadRequest, antwort.StatusCode);
        await FehlerBeimFeld(antwort, "status");
    }

    [Fact]
    public async Task EinzelnerAntrag_UnbekannteId_Liefert404()
    {
        var antwort = await _client.GetAsync("/api/urlaubsantraege/999");

        Assert.Equal(HttpStatusCode.NotFound, antwort.StatusCode);
    }

    [Fact]
    public async Task Aendern_Liefert204_400_404_409()
    {
        var antrag = await Erfassen(new DateOnly(2026, 12, 21), new DateOnly(2027, 1, 3));
        var verlaengert = new UrlaubsantragAendernDto { Startdatum = new DateOnly(2026, 12, 21), Enddatum = new DateOnly(2027, 1, 8) };
        var endeVorStart = new UrlaubsantragAendernDto { Startdatum = new DateOnly(2027, 1, 8), Enddatum = new DateOnly(2026, 12, 21) };

        var ok = await _client.PutAsJsonAsync($"/api/urlaubsantraege/{antrag.Id}", verlaengert, ApiJson.Optionen);
        var ungueltig = await _client.PutAsJsonAsync($"/api/urlaubsantraege/{antrag.Id}", endeVorStart, ApiJson.Optionen);
        var unbekannt = await _client.PutAsJsonAsync("/api/urlaubsantraege/999", verlaengert, ApiJson.Optionen);
        await _client.PutAsync($"/api/urlaubsantraege/{antrag.Id}/genehmigen", null);
        var genehmigt = await _client.PutAsJsonAsync($"/api/urlaubsantraege/{antrag.Id}", verlaengert, ApiJson.Optionen);

        Assert.Equal(HttpStatusCode.NoContent, ok.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, ungueltig.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unbekannt.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, genehmigt.StatusCode);
    }

    [Fact]
    public async Task Genehmigen_Liefert204_DannBeimZweitenMal409_UnbekannteId404()
    {
        var antrag = await Erfassen(new DateOnly(2027, 7, 5), new DateOnly(2027, 7, 9));

        var erstesMal = await _client.PutAsync($"/api/urlaubsantraege/{antrag.Id}/genehmigen", null);
        var zweitesMal = await _client.PutAsync($"/api/urlaubsantraege/{antrag.Id}/genehmigen", null);
        var unbekannt = await _client.PutAsync("/api/urlaubsantraege/999/genehmigen", null);

        Assert.Equal(HttpStatusCode.NoContent, erstesMal.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, zweitesMal.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unbekannt.StatusCode);
    }

    [Fact]
    public async Task Ablehnen_Liefert204_DannBeimZweitenMal409_UnbekannteId404()
    {
        var antrag = await Erfassen(new DateOnly(2027, 7, 5), new DateOnly(2027, 7, 9));

        var erstesMal = await _client.PutAsync($"/api/urlaubsantraege/{antrag.Id}/ablehnen", null);
        var zweitesMal = await _client.PutAsync($"/api/urlaubsantraege/{antrag.Id}/ablehnen", null);
        var unbekannt = await _client.PutAsync("/api/urlaubsantraege/999/ablehnen", null);

        Assert.Equal(HttpStatusCode.NoContent, erstesMal.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, zweitesMal.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unbekannt.StatusCode);
    }

    [Fact]
    public async Task Loeschen_GenehmigterAntrag_Liefert204_UnbekannteId404()
    {
        var antrag = await Erfassen(new DateOnly(2027, 7, 5), new DateOnly(2027, 7, 9));
        await _client.PutAsync($"/api/urlaubsantraege/{antrag.Id}/genehmigen", null);

        var geloescht = await _client.DeleteAsync($"/api/urlaubsantraege/{antrag.Id}");
        var danach = await _client.GetAsync($"/api/urlaubsantraege/{antrag.Id}");
        var unbekannt = await _client.DeleteAsync("/api/urlaubsantraege/999");

        Assert.Equal(HttpStatusCode.NoContent, geloescht.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, danach.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unbekannt.StatusCode);
    }
}
