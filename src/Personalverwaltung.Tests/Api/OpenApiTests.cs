using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;

namespace Personalverwaltung.Tests.Api;

/// <summary>
/// Integrationstests für die API-Dokumentation (TS-02, Kapitel 8.1): Die OpenAPI-Beschreibung unter
/// /openapi/v1.json beschreibt alle Endpunkte aus Kapitel 8.2 mit ihren Statuscodes, und Swagger UI
/// läuft unter /swagger. Beides gibt es nur im Development-Modus.
/// </summary>
/// <remarks>
/// WebApplicationFactory startet die API standardmäßig im Development-Modus, deshalb sind
/// OpenAPI und Swagger in diesen Tests aktiv. Nur der letzte Test schaltet auf Production um.
/// </remarks>
public sealed class OpenApiTests : IDisposable
{
    private readonly ApiFactory _factory = new();
    private readonly HttpClient _client;

    public OpenApiTests()
    {
        _client = _factory.CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    // Lädt /openapi/v1.json und gibt das JSON-Dokument zurück.
    private async Task<JsonDocument> OpenApiLaden()
    {
        var antwort = await _client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        return JsonDocument.Parse(await antwort.Content.ReadAsStringAsync());
    }

    // Methode, Route und erwartete Statuscodes genau wie in der Tabelle in Kapitel 8.2.
    public static TheoryData<string, string, string> EndpunkteAusKapitel8 => new()
    {
        { "get", "/api/abteilungen", "200" },
        { "get", "/api/abteilungen/{id}", "200,404" },
        { "post", "/api/abteilungen", "201,400,409" },
        { "put", "/api/abteilungen/{id}", "204,400,404,409" },
        { "delete", "/api/abteilungen/{id}", "204,404,409" },
        { "get", "/api/mitarbeiter", "200" },
        { "get", "/api/mitarbeiter/{id}", "200,404" },
        { "post", "/api/mitarbeiter", "201,400,409" },
        { "put", "/api/mitarbeiter/{id}", "204,400,404,409" },
        { "delete", "/api/mitarbeiter/{id}", "204,404" },
        { "get", "/api/urlaubsantraege", "200,400" },
        { "get", "/api/urlaubsantraege/{id}", "200,404" },
        { "post", "/api/urlaubsantraege", "201,400,404,409" },
        { "put", "/api/urlaubsantraege/{id}", "204,400,404,409" },
        { "put", "/api/urlaubsantraege/{id}/genehmigen", "204,404,409" },
        { "put", "/api/urlaubsantraege/{id}/ablehnen", "204,404,409" },
        { "delete", "/api/urlaubsantraege/{id}", "204,404" },
    };

    [Theory]
    [MemberData(nameof(EndpunkteAusKapitel8))]
    public async Task OpenApi_Endpunkt_HatDieStatuscodesAusKapitel8(string methode, string route, string statuscodes)
    {
        using var json = await OpenApiLaden();

        var operation = json.RootElement.GetProperty("paths").GetProperty(route).GetProperty(methode);
        var dokumentiert = operation.GetProperty("responses").EnumerateObject().Select(r => r.Name).Order();

        Assert.Equal(statuscodes.Split(','), dokumentiert);
    }

    [Fact]
    public async Task OpenApi_BeschreibtGenau17Endpunkte()
    {
        using var json = await OpenApiLaden();

        // Jede Route kann mehrere Methoden haben (GET, PUT, ...); gezählt wird jede Methode einzeln.
        // Andere Einträge unter einer Route (z. B. "parameters") sind keine Endpunkte.
        string[] methoden = ["get", "post", "put", "delete", "patch"];
        var anzahl = json.RootElement.GetProperty("paths").EnumerateObject()
            .Sum(route => route.Value.EnumerateObject().Count(eintrag => methoden.Contains(eintrag.Name)));

        Assert.Equal(17, anzahl);
    }

    [Fact]
    public async Task OpenApi_DatumImSchema_HatFormatTagMonatJahr()
    {
        using var json = await OpenApiLaden();

        // Stellvertretend für alle DateOnly-Felder: das Startdatum eines neuen Urlaubsantrags.
        var startdatum = json.RootElement.GetProperty("components").GetProperty("schemas")
            .GetProperty("UrlaubsantragErstellenDto").GetProperty("properties").GetProperty("startdatum");

        // Kein "format": "date" (das wäre yyyy-MM-dd), stattdessen Muster und Beispiel in dd-MM-yyyy.
        Assert.False(startdatum.TryGetProperty("format", out _), "Das Datum hat noch format 'date'.");
        Assert.Equal(@"^\d{2}-\d{2}-\d{4}$", startdatum.GetProperty("pattern").GetString());
        Assert.Equal("21-12-2026", startdatum.GetProperty("examples")[0].GetString());
    }

    [Fact]
    public async Task SwaggerUi_IstUnterSwaggerErreichbar()
    {
        var antwort = await _client.GetAsync("/swagger/index.html");

        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        Assert.Contains("Swagger UI", await antwort.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task OpenApiUndSwagger_ImProductionModus_Liefern404()
    {
        // Eigener Client mit derselben Test-Datenbank, aber im Production-Modus.
        // Direkt über https, damit UseHttpsRedirection nicht mit 307 dazwischenfunkt.
        using var production = _factory.WithWebHostBuilder(b => b.UseEnvironment("Production"));
        using var client = production.CreateClient(new() { BaseAddress = new Uri("https://localhost") });

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/openapi/v1.json")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/swagger/index.html")).StatusCode);
    }
}
