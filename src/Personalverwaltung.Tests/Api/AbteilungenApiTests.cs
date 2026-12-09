using System.Net;
using System.Net.Http.Json;
using Personalverwaltung.Shared.Dtos;

namespace Personalverwaltung.Tests.Api;

/// <summary>
/// Integrationstests für /api/abteilungen (US-05, Testfälle aus Kapitel 11.2):
/// echte HTTP-Anfragen an die API, mit eigener In-Memory-Datenbank (siehe ApiFactory).
/// </summary>
public sealed class AbteilungenApiTests : IDisposable
{
    private readonly ApiFactory _factory = new();
    private readonly HttpClient _client;

    public AbteilungenApiTests()
    {
        _client = _factory.CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task TF09_LeereAbteilungLoeschen_Liefert204()
    {
        // Leere Abteilung anlegen (die Seed-Abteilungen haben alle Mitarbeiter).
        var anlegen = await _client.PostAsJsonAsync("/api/abteilungen", new AbteilungSpeichernDto { Name = "Einkauf" }, ApiJson.Optionen);
        Assert.Equal(HttpStatusCode.Created, anlegen.StatusCode);
        var neu = await anlegen.Content.ReadFromJsonAsync<AbteilungDto>(ApiJson.Optionen);
        Assert.NotNull(neu);

        var loeschen = await _client.DeleteAsync($"/api/abteilungen/{neu.Id}");

        Assert.Equal(HttpStatusCode.NoContent, loeschen.StatusCode);
        // Danach ist die Abteilung weg.
        var lesen = await _client.GetAsync($"/api/abteilungen/{neu.Id}");
        Assert.Equal(HttpStatusCode.NotFound, lesen.StatusCode);
    }
}
