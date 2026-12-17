using Personalverwaltung.Api.Models;
using Personalverwaltung.Api.Services;
using Personalverwaltung.Shared.Dtos;
using Personalverwaltung.Shared.Enums;

namespace Personalverwaltung.Tests.Services;

/// <summary>
/// Unit-Tests für das Urlaubskonto (Regel R7, Testfälle TF-22 bis TF-26 und TF-29 aus Kapitel 11.2):
/// Resturlaub = Urlaubstage minus Werktage aller genehmigten Anträge.
/// </summary>
/// <remarks>
/// Der Service kennt keine HTTP-Codes. "Liefert409" heißt hier: Er wirft eine KonfliktException,
/// die der Controller in 409 umsetzt.
/// Alle Tests nutzen Mitarbeiter 1 "Anna Schmidt" aus dem Seed (30 Urlaubstage, keine Anträge).
/// Zum Nachrechnen: Jeder Zeitraum Montag bis Freitag hat 5 Werktage, z. B. 01.03.–05.03.2027.
/// </remarks>
public sealed class ResturlaubTests : IDisposable
{
    private const int MitarbeiterId = 1;

    private readonly TestDatenbank _datenbank = new();

    public void Dispose() => _datenbank.Dispose();

    /// <summary>Setzt die Urlaubstage des Mitarbeiters direkt in der Datenbank.</summary>
    private async Task UrlaubstageSetzen(int urlaubstage)
    {
        using var db = _datenbank.NeuerKontext();
        var mitarbeiter = await db.Mitarbeiter.FindAsync(MitarbeiterId);
        mitarbeiter!.Urlaubstage = urlaubstage;
        await db.SaveChangesAsync();
    }

    /// <summary>Legt einen Antrag direkt in der Datenbank an (auch in Status, die der Service nicht anlegt).</summary>
    private async Task<int> AntragAnlegen(DateOnly start, DateOnly ende, UrlaubsStatus status)
    {
        using var db = _datenbank.NeuerKontext();
        var antrag = new Urlaubsantrag
        {
            MitarbeiterId = MitarbeiterId,
            Startdatum = start,
            Enddatum = ende,
            Status = status,
            ErstelltAm = DateTime.UtcNow
        };
        db.Urlaubsantraege.Add(antrag);
        await db.SaveChangesAsync();
        return antrag.Id;
    }

    /// <summary>Liest den Resturlaub so, wie die API ihn liefert (MitarbeiterDto).</summary>
    private async Task<int> Resturlaub()
    {
        using var db = _datenbank.NeuerKontext();
        var mitarbeiter = await new MitarbeiterService(db).GetByIdAsync(MitarbeiterId);
        return mitarbeiter!.Resturlaub;
    }

    private static UrlaubsantragErstellenDto Eingabe(DateOnly start, DateOnly ende) => new()
    {
        MitarbeiterId = MitarbeiterId,
        Startdatum = start,
        Enddatum = ende
    };

    /// <summary>Eingaben für Mitarbeiter 1 wie im Seed, nur mit anderen Urlaubstagen.</summary>
    private static MitarbeiterSpeichernDto AnnaMitUrlaubstagen(int urlaubstage) => new()
    {
        Vorname = "Anna",
        Nachname = "Schmidt",
        Email = "anna.schmidt@firma.de",
        Position = "Vertriebsleiterin",
        Eintrittsdatum = new DateOnly(2018, 4, 1),
        Urlaubstage = urlaubstage,
        AbteilungId = 1
    };

    // ---------- Testfälle aus Kapitel 11.2 ----------

    [Fact]
    public async Task TF22_AntragMitMehrWerktagenAlsResturlaub_Liefert409()
    {
        // 10 Urlaubstage, davon 5 genehmigt: Resturlaub 5.
        await UrlaubstageSetzen(10);
        await AntragAnlegen(new DateOnly(2027, 1, 4), new DateOnly(2027, 1, 8), UrlaubsStatus.Genehmigt);
        using var db = _datenbank.NeuerKontext();
        var service = new UrlaubsantragService(db);

        // 01.03.–08.03.2027 sind 6 Werktage (Mo–Fr und der folgende Montag).
        var fehler = await Assert.ThrowsAsync<KonfliktException>(() =>
            service.CreateAsync(Eingabe(new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 8))));

        Assert.Equal("Nicht genug Urlaubstage: 5 verfügbar, 6 beantragt.", fehler.Message);
        // Nichts gespeichert: Es gibt weiterhin nur den genehmigten Antrag.
        Assert.Single(await service.GetAllAsync(MitarbeiterId, status: null));
    }

    [Fact]
    public async Task TF23_AntragMitGenauSovielenWerktagenWieResturlaub_WirdGespeichert()
    {
        await UrlaubstageSetzen(10);
        await AntragAnlegen(new DateOnly(2027, 1, 4), new DateOnly(2027, 1, 8), UrlaubsStatus.Genehmigt);
        using var db = _datenbank.NeuerKontext();
        var service = new UrlaubsantragService(db);

        var neu = await service.CreateAsync(Eingabe(new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 5)));

        Assert.NotNull(neu);
        Assert.Equal(5, neu.Werktage);
        Assert.Equal(UrlaubsStatus.Beantragt, neu.Status);
    }

    [Fact]
    public async Task TF24_NurGenehmigteAntraegeVerringernDenResturlaub()
    {
        // Je 5 Werktage in allen drei Status; nur der genehmigte zählt.
        await AntragAnlegen(new DateOnly(2027, 1, 4), new DateOnly(2027, 1, 8), UrlaubsStatus.Beantragt);
        await AntragAnlegen(new DateOnly(2027, 2, 1), new DateOnly(2027, 2, 5), UrlaubsStatus.Abgelehnt);
        await AntragAnlegen(new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 5), UrlaubsStatus.Genehmigt);

        Assert.Equal(25, await Resturlaub());
    }

    [Fact]
    public async Task TF25_ZweitenAntragGenehmigenOhneGenugResturlaub_Liefert409UndStatusBleibtBeantragt()
    {
        // Zwei beantragte Anträge passen einzeln in 10 Urlaubstage (5 und 6), zusammen nicht.
        await UrlaubstageSetzen(10);
        var erster = await AntragAnlegen(new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 5), UrlaubsStatus.Beantragt);
        var zweiter = await AntragAnlegen(new DateOnly(2027, 4, 5), new DateOnly(2027, 4, 12), UrlaubsStatus.Beantragt);
        using var db = _datenbank.NeuerKontext();
        var service = new UrlaubsantragService(db);

        Assert.True(await service.GenehmigenAsync(erster));
        var fehler = await Assert.ThrowsAsync<KonfliktException>(() => service.GenehmigenAsync(zweiter));

        Assert.Equal("Nicht genug Urlaubstage: 5 verfügbar, 6 beantragt.", fehler.Message);
        using var pruefung = _datenbank.NeuerKontext();
        Assert.Equal(UrlaubsStatus.Beantragt, (await pruefung.Urlaubsantraege.FindAsync(zweiter))!.Status);
    }

    [Fact]
    public async Task TF26_GenehmigtenAntragLoeschen_ResturlaubSteigtWieder()
    {
        var id = await AntragAnlegen(new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 5), UrlaubsStatus.Genehmigt);
        Assert.Equal(25, await Resturlaub());

        using (var db = _datenbank.NeuerKontext())
        {
            Assert.True(await new UrlaubsantragService(db).DeleteAsync(id));
        }

        Assert.Equal(30, await Resturlaub());
    }

    [Fact]
    public async Task TF29_UrlaubstageUnterGenehmigteTageSenken_Liefert409()
    {
        // 5 Tage genehmigt: Weniger als 5 Urlaubstage geht nicht.
        await AntragAnlegen(new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 5), UrlaubsStatus.Genehmigt);
        using var db = _datenbank.NeuerKontext();
        var service = new MitarbeiterService(db);

        var fehler = await Assert.ThrowsAsync<KonfliktException>(() =>
            service.UpdateAsync(MitarbeiterId, AnnaMitUrlaubstagen(4)));

        Assert.Equal("Die Urlaubstage können nicht auf 4 gesenkt werden: Es sind bereits 5 Tage genehmigt.", fehler.Message);
        using var pruefung = _datenbank.NeuerKontext();
        Assert.Equal(30, (await pruefung.Mitarbeiter.FindAsync(MitarbeiterId))!.Urlaubstage);
    }

    // ---------- Weitere Fälle zu R7 ----------

    [Fact]
    public async Task UrlaubstageGenauAufGenehmigteTageSenken_IstErlaubt()
    {
        await AntragAnlegen(new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 5), UrlaubsStatus.Genehmigt);
        using (var db = _datenbank.NeuerKontext())
        {
            Assert.True(await new MitarbeiterService(db).UpdateAsync(MitarbeiterId, AnnaMitUrlaubstagen(5)));
        }

        Assert.Equal(0, await Resturlaub());
    }

    [Fact]
    public async Task MehrGenehmigtAlsUrlaubstage_AndereFelderAendernBleibtErlaubt()
    {
        // Wie in einer Datenbank von vor R7: 30 Urlaubstage, aber 35 Werktage genehmigt (7 Wochen, Resturlaub -5).
        await AntragAnlegen(new DateOnly(2027, 3, 1), new DateOnly(2027, 4, 16), UrlaubsStatus.Genehmigt);
        Assert.Equal(-5, await Resturlaub());
        using var db = _datenbank.NeuerKontext();
        var dto = AnnaMitUrlaubstagen(30);
        dto.Position = "Bereichsleiterin";

        // Die Urlaubstage werden nicht gesenkt, also kein Konflikt.
        Assert.True(await new MitarbeiterService(db).UpdateAsync(MitarbeiterId, dto));
    }

    [Fact]
    public async Task AntragAendern_MehrWerktageAlsResturlaub_Liefert409UndZeitraumBleibt()
    {
        await UrlaubstageSetzen(5);
        var id = await AntragAnlegen(new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 5), UrlaubsStatus.Beantragt);
        using var db = _datenbank.NeuerKontext();
        var service = new UrlaubsantragService(db);

        // Verlängern um den folgenden Montag: 6 Werktage bei 5 Urlaubstagen.
        var dto = new UrlaubsantragAendernDto { Startdatum = new DateOnly(2027, 3, 1), Enddatum = new DateOnly(2027, 3, 8) };
        var fehler = await Assert.ThrowsAsync<KonfliktException>(() => service.UpdateAsync(id, dto));

        Assert.Equal("Nicht genug Urlaubstage: 5 verfügbar, 6 beantragt.", fehler.Message);
        using var pruefung = _datenbank.NeuerKontext();
        Assert.Equal(new DateOnly(2027, 3, 5), (await pruefung.Urlaubsantraege.FindAsync(id))!.Enddatum);
    }

    [Fact]
    public async Task AntragAendern_ZaehltSichSelbstNichtMit()
    {
        // 5 Urlaubstage und ein beantragter Antrag über 5 Tage: Ändern auf einen anderen Zeitraum mit
        // ebenfalls 5 Tagen ist erlaubt, der Antrag verbraucht noch keine Tage.
        await UrlaubstageSetzen(5);
        var id = await AntragAnlegen(new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 5), UrlaubsStatus.Beantragt);
        using var db = _datenbank.NeuerKontext();
        var service = new UrlaubsantragService(db);

        var dto = new UrlaubsantragAendernDto { Startdatum = new DateOnly(2027, 3, 8), Enddatum = new DateOnly(2027, 3, 12) };

        Assert.True(await service.UpdateAsync(id, dto));
    }

    [Fact]
    public async Task NeuerMitarbeiter_ResturlaubSindAlleUrlaubstage()
    {
        using var db = _datenbank.NeuerKontext();
        var service = new MitarbeiterService(db);
        var dto = AnnaMitUrlaubstagen(24);
        dto.Email = "lisa.neu@firma.de";

        var neu = await service.CreateAsync(dto);

        Assert.Equal(24, neu.Urlaubstage);
        Assert.Equal(24, neu.Resturlaub);
    }

    [Fact]
    public async Task Liste_EnthaeltResturlaubJedesMitarbeiters()
    {
        await AntragAnlegen(new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 5), UrlaubsStatus.Genehmigt);
        using var db = _datenbank.NeuerKontext();

        var liste = await new MitarbeiterService(db).GetAllAsync(suche: null, abteilungId: null);

        Assert.Equal(25, liste.Single(m => m.Id == MitarbeiterId).Resturlaub);
        // Alle anderen haben keine Anträge: Resturlaub gleich Urlaubstage (Seed: 30).
        Assert.All(liste.Where(m => m.Id != MitarbeiterId), m => Assert.Equal(30, m.Resturlaub));
    }
}
