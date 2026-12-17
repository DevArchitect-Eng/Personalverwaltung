using Personalverwaltung.Api.Models;
using Personalverwaltung.Api.Services;
using Personalverwaltung.Shared.Dtos;
using Personalverwaltung.Shared.Enums;

namespace Personalverwaltung.Tests.Services;

/// <summary>
/// Unit-Tests für MitarbeiterService (US-01 bis US-04 und US-06, Regeln R1 und R3,
/// Testfälle aus Kapitel 11.2).
/// </summary>
/// <remarks>
/// Der Service kennt keine HTTP-Codes. "Liefert409" heißt hier: Er wirft eine KonfliktException,
/// die der Controller in 409 umsetzt. Die Namen folgen der Spezifikation.
/// Genutzt werden die Seed-Daten (Abteilung 1 "Vertrieb" mit 4, Abteilung 2 mit 3 Mitarbeitern;
/// "Müller" ist Mitarbeiter 2). Eigene Testdaten haben Namen, die nicht im Seed vorkommen.
/// </remarks>
public sealed class MitarbeiterServiceTests : IDisposable
{
    private readonly TestDatenbank _datenbank = new();

    public void Dispose() => _datenbank.Dispose();

    private static MitarbeiterSpeichernDto GueltigeEingabe(string email = "eva.neumann@firma.de") => new()
    {
        Vorname = "Eva",
        Nachname = "Neumann",
        Email = email,
        Position = "Praktikantin",
        Eintrittsdatum = new DateOnly(2026, 12, 1),
        Urlaubstage = 30,
        AbteilungId = 1
    };

    [Fact]
    public async Task TF01_MitarbeiterMitGueltigenDaten_WirdGespeichert()
    {
        using var db = _datenbank.NeuerKontext();
        var service = new MitarbeiterService(db);

        var neu = await service.CreateAsync(GueltigeEingabe());

        Assert.True(neu.Id > 0);
        Assert.Equal("Vertrieb", neu.AbteilungName);

        // Aus der Datenbank gelesen (neuer Kontext): Der Mitarbeiter ist wirklich gespeichert.
        using var pruefung = _datenbank.NeuerKontext();
        var gespeichert = await pruefung.Mitarbeiter.FindAsync(neu.Id);
        Assert.NotNull(gespeichert);
        Assert.Equal("Neumann", gespeichert.Nachname);
        Assert.Equal(new DateOnly(2026, 12, 1), gespeichert.Eintrittsdatum);
    }

    [Fact]
    public async Task TF04_VorhandeneEmail_Liefert409()
    {
        using var db = _datenbank.NeuerKontext();
        var service = new MitarbeiterService(db);

        // E-Mail von Anna Schmidt (Seed), anders geschrieben: Der Vergleich ignoriert Groß-/Kleinschreibung.
        var dto = GueltigeEingabe("Anna.Schmidt@firma.de");

        await Assert.ThrowsAsync<KonfliktException>(() => service.CreateAsync(dto));

        // Es ist kein elfter Mitarbeiter entstanden.
        using var pruefung = _datenbank.NeuerKontext();
        Assert.Equal(10, pruefung.Mitarbeiter.Count());
    }

    [Fact]
    public async Task TF04_EmailEinesAnderenMitarbeiters_BeimAendernLiefert409()
    {
        using var db = _datenbank.NeuerKontext();
        var service = new MitarbeiterService(db);

        // Mitarbeiter 2 (Müller) versucht, die E-Mail von Mitarbeiter 1 zu übernehmen.
        var dto = GueltigeEingabe("anna.schmidt@firma.de");

        await Assert.ThrowsAsync<KonfliktException>(() => service.UpdateAsync(2, dto));
    }

    [Fact]
    public async Task EigeneEmailBehalten_BeimAendernIstErlaubt()
    {
        using var db = _datenbank.NeuerKontext();
        var service = new MitarbeiterService(db);

        // Nur die Position ändern, E-Mail bleibt die von Mitarbeiter 1 selbst.
        var dto = GueltigeEingabe("anna.schmidt@firma.de");
        dto.Position = "Geschäftsführerin";

        Assert.True(await service.UpdateAsync(1, dto));

        var geaendert = await service.GetByIdAsync(1);
        Assert.Equal("Geschäftsführerin", geaendert!.Position);
    }

    [Fact]
    public async Task UnbekannteAbteilung_LiefertEingabefehlerBeimFeldAbteilungId()
    {
        using var db = _datenbank.NeuerKontext();
        var service = new MitarbeiterService(db);

        var dto = GueltigeEingabe();
        dto.AbteilungId = 999;

        var ex = await Assert.ThrowsAsync<EingabeFehlerException>(() => service.CreateAsync(dto));
        Assert.Equal("AbteilungId", ex.Feld);
    }

    [Fact]
    public async Task UnbekannterMitarbeiter_BeimAendernUndLoeschen_LiefertFalse()
    {
        using var db = _datenbank.NeuerKontext();
        var service = new MitarbeiterService(db);

        Assert.False(await service.UpdateAsync(999, GueltigeEingabe()));
        Assert.False(await service.DeleteAsync(999));
        Assert.Null(await service.GetByIdAsync(999));
    }

    [Fact]
    public async Task TF06_MitarbeiterMitZweiAntraegenLoeschen_MitarbeiterUndAntraegeWeg()
    {
        // Zwei Urlaubsanträge für Mitarbeiter 3 anlegen.
        using (var vorbereitung = _datenbank.NeuerKontext())
        {
            vorbereitung.Urlaubsantraege.AddRange(
                new Urlaubsantrag
                {
                    MitarbeiterId = 3,
                    Startdatum = new DateOnly(2027, 7, 5),
                    Enddatum = new DateOnly(2027, 7, 9),
                    Status = UrlaubsStatus.Beantragt,
                    ErstelltAm = DateTime.UtcNow
                },
                new Urlaubsantrag
                {
                    MitarbeiterId = 3,
                    Startdatum = new DateOnly(2027, 8, 2),
                    Enddatum = new DateOnly(2027, 8, 6),
                    Status = UrlaubsStatus.Genehmigt,
                    ErstelltAm = DateTime.UtcNow
                });
            await vorbereitung.SaveChangesAsync();
        }

        using var db = _datenbank.NeuerKontext();
        var service = new MitarbeiterService(db);

        Assert.True(await service.DeleteAsync(3));

        using var pruefung = _datenbank.NeuerKontext();
        Assert.Null(await pruefung.Mitarbeiter.FindAsync(3));
        Assert.Empty(pruefung.Urlaubsantraege.Where(u => u.MitarbeiterId == 3));
    }

    [Fact]
    public async Task TF10_SucheMuel_LiefertMueller()
    {
        using var db = _datenbank.NeuerKontext();
        var service = new MitarbeiterService(db);

        var kleinGeschrieben = await service.GetAllAsync("mül", abteilungId: null);
        var grossGeschrieben = await service.GetAllAsync("MÜL", abteilungId: null);

        // Genau Thomas Müller, auch bei Großbuchstaben mit Umlaut (SQLite allein würde "MÜL" nicht finden).
        Assert.Equal("Müller", Assert.Single(kleinGeschrieben).Nachname);
        Assert.Equal("Müller", Assert.Single(grossGeschrieben).Nachname);
    }

    [Fact]
    public async Task Suche_FindetAuchImVornamen()
    {
        using var db = _datenbank.NeuerKontext();
        var service = new MitarbeiterService(db);

        var ergebnis = await service.GetAllAsync("lena", abteilungId: null);

        Assert.Equal("Koch", Assert.Single(ergebnis).Nachname);
    }

    [Fact]
    public async Task TF11_FilterAbteilung2_LiefertNurMitarbeiterDieserAbteilung()
    {
        using var db = _datenbank.NeuerKontext();
        var service = new MitarbeiterService(db);

        var ergebnis = await service.GetAllAsync(suche: null, abteilungId: 2);

        Assert.Equal(3, ergebnis.Count);
        Assert.All(ergebnis, m =>
        {
            Assert.Equal(2, m.AbteilungId);
            Assert.Equal("Personal", m.AbteilungName);
        });
    }

    [Fact]
    public async Task SucheUndAbteilungsfilter_LassenSichKombinieren()
    {
        using var db = _datenbank.NeuerKontext();
        var service = new MitarbeiterService(db);

        // "e" kommt in vielen Namen vor; zusammen mit Abteilung 3 (IT) bleiben nur deren Mitarbeiter übrig.
        var ergebnis = await service.GetAllAsync("e", abteilungId: 3);
        Assert.NotEmpty(ergebnis);
        Assert.All(ergebnis, m => Assert.Equal(3, m.AbteilungId));

        // "Müller" arbeitet im Vertrieb, nicht in der IT.
        Assert.Empty(await service.GetAllAsync("müller", abteilungId: 3));
    }

    [Fact]
    public async Task Liste_IstNachNachnameDannVornameSortiert()
    {
        using var db = _datenbank.NeuerKontext();
        var service = new MitarbeiterService(db);

        // Zweiten "Schmidt" anlegen, dessen Vorname vor "Anna" einsortiert wird.
        var dto = GueltigeEingabe("aaron.schmidt@firma.de");
        dto.Vorname = "Aaron";
        dto.Nachname = "Schmidt";
        await service.CreateAsync(dto);

        var liste = await service.GetAllAsync(suche: null, abteilungId: null);

        var deutsch = StringComparer.Create(new System.Globalization.CultureInfo("de-DE"), true);
        var erwartet = liste.OrderBy(m => m.Nachname, deutsch).ThenBy(m => m.Vorname, deutsch).Select(m => m.Id);
        Assert.Equal(erwartet, liste.Select(m => m.Id));

        var namen = liste.Select(m => $"{m.Nachname} {m.Vorname}").ToList();
        Assert.True(namen.IndexOf("Schmidt Aaron") < namen.IndexOf("Schmidt Anna"));
    }
}
