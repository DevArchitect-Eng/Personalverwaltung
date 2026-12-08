using Personalverwaltung.Api.Services;
using Personalverwaltung.Shared.Dtos;

namespace Personalverwaltung.Tests.Services;

/// <summary>
/// Unit-Tests für AbteilungService (US-05, Regeln R1 und R2, Testfälle aus Kapitel 11.2).
/// </summary>
/// <remarks>
/// Der Service kennt keine HTTP-Codes. "Liefert409" heißt hier: Er wirft eine KonfliktException,
/// die der Controller in 409 umsetzt. Die Namen folgen der Spezifikation.
/// Genutzt werden die Seed-Daten: Abteilung 1 "Vertrieb" mit 4 Mitarbeitern.
/// </remarks>
public sealed class AbteilungServiceTests : IDisposable
{
    private readonly TestDatenbank _datenbank = new();

    public void Dispose() => _datenbank.Dispose();

    [Fact]
    public async Task TF07_VorhandenerAbteilungsname_Liefert409()
    {
        using var db = _datenbank.NeuerKontext();
        var service = new AbteilungService(db);

        // "vertrieb" klein geschrieben: Der Vergleich ignoriert Groß-/Kleinschreibung.
        var dto = new AbteilungSpeichernDto { Name = "vertrieb" };

        await Assert.ThrowsAsync<KonfliktException>(() => service.CreateAsync(dto));

        // Es ist keine zweite Abteilung entstanden.
        using var pruefung = _datenbank.NeuerKontext();
        Assert.Single(pruefung.Abteilungen, a => a.Name.Equals("Vertrieb", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task TF08_AbteilungMitMitarbeiternLoeschen_Liefert409()
    {
        using var db = _datenbank.NeuerKontext();
        var service = new AbteilungService(db);

        var ex = await Assert.ThrowsAsync<KonfliktException>(() => service.DeleteAsync(1));
        Assert.Contains("4 Mitarbeiter", ex.Message);

        // Die Abteilung bleibt bestehen.
        using var pruefung = _datenbank.NeuerKontext();
        Assert.NotNull(await pruefung.Abteilungen.FindAsync(1));
    }
}
