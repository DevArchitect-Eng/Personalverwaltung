using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Personalverwaltung.Tests.Api;

/// <summary>
/// Integrationstests für das Datumsformat im JSON (Kapitel 8.1): Die API liest und schreibt
/// Datumswerte als dd-MM-yyyy, weil Program.cs den DateOnlyJsonConverter registriert.
/// </summary>
/// <remarks>
/// Diese Tests senden und lesen bewusst rohen JSON-Text statt DTOs. Nur so sieht man, welches
/// Format tatsächlich über die Leitung geht.
/// </remarks>
public sealed class DatumsformatApiTests : IDisposable
{
    private readonly ApiFactory _factory = new();
    private readonly HttpClient _client;

    public DatumsformatApiTests()
    {
        _client = _factory.CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    // Schickt einen Urlaubsantrag für Mitarbeiter 1 mit den Datumswerten genau so, wie sie übergeben werden.
    private Task<HttpResponseMessage> AntragAlsTextSenden(string start, string ende)
    {
        var json = $$"""{"mitarbeiterId":1,"startdatum":"{{start}}","enddatum":"{{ende}}","kommentar":"Weihnachten"}""";
        return _client.PostAsync("/api/urlaubsantraege", new StringContent(json, Encoding.UTF8, "application/json"));
    }

    [Fact]
    public async Task Urlaubsantrag_DatumAlsTagMonatJahr_WirdAngenommenUndSoZurueckgegeben()
    {
        var antwort = await AntragAlsTextSenden("21-12-2026", "23-12-2026");

        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);
        var text = await antwort.Content.ReadAsStringAsync();
        Assert.Contains("\"startdatum\":\"21-12-2026\"", text);
        Assert.Contains("\"enddatum\":\"23-12-2026\"", text);
    }

    [Fact]
    public async Task Urlaubsantrag_DatumImIsoFormat_Liefert400MitFehlerBeimFeldStartdatum()
    {
        var antwort = await AntragAlsTextSenden("2026-12-21", "23-12-2026");

        Assert.Equal(HttpStatusCode.BadRequest, antwort.StatusCode);

        // Bei JSON-Lesefehlern nennt ASP.NET Core das Feld als JSON-Pfad, hier "$.startdatum".
        using var json = JsonDocument.Parse(await antwort.Content.ReadAsStringAsync());
        Assert.True(json.RootElement.GetProperty("errors").TryGetProperty("$.startdatum", out _),
            "Kein Fehler beim Feld '$.startdatum'.");
    }

    [Fact]
    public async Task Mitarbeiter_Eintrittsdatum_WirdAlsTagMonatJahrGeliefert()
    {
        var text = await _client.GetStringAsync("/api/mitarbeiter/1");

        Assert.Matches(new Regex("\"eintrittsdatum\":\"\\d{2}-\\d{2}-\\d{4}\""), text);
    }
}
