using Personalverwaltung.Api.Models;
using Personalverwaltung.Api.Services;
using Personalverwaltung.Shared.Dtos;
using Personalverwaltung.Shared.Enums;

namespace Personalverwaltung.Tests.Services;

/// <summary>
/// Unit-Tests für UrlaubsantragService (US-07, Regeln R4 bis R6, Testfälle aus Kapitel 11.2).
/// </summary>
/// <remarks>
/// Der Service kennt keine HTTP-Codes. "Liefert400" heißt hier: Er wirft eine EingabeFehlerException,
/// "Liefert409": eine KonfliktException. Der Controller setzt sie in 400 bzw. 409 um.
/// Der Seed enthält keine Urlaubsanträge; jeder Test legt seine Anträge selbst an.
/// Mitarbeiter 1 ist "Anna Schmidt", Mitarbeiter 2 "Thomas Müller" (Seed).
/// </remarks>
public sealed class UrlaubsantragServiceTests : IDisposable
{
    private readonly TestDatenbank _datenbank = new();

    public void Dispose() => _datenbank.Dispose();

    /// <summary>Legt einen Antrag direkt in der Datenbank an (auch in Status, die der Service nicht anlegt).</summary>
    private async Task<int> AntragAnlegen(int mitarbeiterId, DateOnly start, DateOnly ende, UrlaubsStatus status)
    {
        using var db = _datenbank.NeuerKontext();
        var antrag = new Urlaubsantrag
        {
            MitarbeiterId = mitarbeiterId,
            Startdatum = start,
            Enddatum = ende,
            Status = status,
            ErstelltAm = DateTime.UtcNow
        };
        db.Urlaubsantraege.Add(antrag);
        await db.SaveChangesAsync();
        return antrag.Id;
    }

    /// <summary>Liest einen Antrag mit neuem Kontext direkt aus der Datenbank.</summary>
    private async Task<Urlaubsantrag?> AusDatenbank(int id)
    {
        using var db = _datenbank.NeuerKontext();
        return await db.Urlaubsantraege.FindAsync(id);
    }

    private static UrlaubsantragErstellenDto Eingabe(int mitarbeiterId, DateOnly start, DateOnly ende) => new()
    {
        MitarbeiterId = mitarbeiterId,
        Startdatum = start,
        Enddatum = ende,
        Kommentar = "Familienurlaub"
    };

    // ---------- Testfälle aus Kapitel 11.2 ----------

    [Fact]
    public async Task TF12_AntragMitEndeVorStart_Liefert400()
    {
        using var db = _datenbank.NeuerKontext();
        var service = new UrlaubsantragService(db);

        var fehler = await Assert.ThrowsAsync<EingabeFehlerException>(() =>
            service.CreateAsync(Eingabe(1, new DateOnly(2026, 12, 21), new DateOnly(2026, 12, 18))));

        Assert.Equal("Enddatum", fehler.Feld);
        using var pruefung = _datenbank.NeuerKontext();
        Assert.Empty(pruefung.Urlaubsantraege);
    }

    [Fact]
    public async Task TF13_AntragUeberschneidetGenehmigtenAntrag_Liefert409()
    {
        await AntragAnlegen(1, new DateOnly(2027, 7, 5), new DateOnly(2027, 7, 16), UrlaubsStatus.Genehmigt);
        using var db = _datenbank.NeuerKontext();
        var service = new UrlaubsantragService(db);

        // Überschneidet sich nur am 16.07. (beide Tage inklusive).
        await Assert.ThrowsAsync<KonfliktException>(() =>
            service.CreateAsync(Eingabe(1, new DateOnly(2027, 7, 16), new DateOnly(2027, 7, 23))));

        using var pruefung = _datenbank.NeuerKontext();
        Assert.Single(pruefung.Urlaubsantraege);
    }

    [Fact]
    public async Task TF14_Werktage0712Bis1312_2026_Liefert5()
    {
        using var db = _datenbank.NeuerKontext();
        var service = new UrlaubsantragService(db);

        // 07.12.2026 ist ein Montag, 13.12.2026 ein Sonntag.
        var neu = await service.CreateAsync(Eingabe(1, new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 13)));

        Assert.NotNull(neu);
        Assert.Equal(5, neu.Werktage);
        // Auch die Liste rechnet die Werktage aus.
        var liste = await service.GetAllAsync(mitarbeiterId: null, status: null);
        Assert.Equal(5, Assert.Single(liste).Werktage);
    }

    [Fact]
    public async Task TF15_BeantragtenAntragGenehmigen_StatusIstGenehmigt()
    {
        var id = await AntragAnlegen(1, new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 5), UrlaubsStatus.Beantragt);
        using var db = _datenbank.NeuerKontext();
        var service = new UrlaubsantragService(db);

        var gefunden = await service.GenehmigenAsync(id);

        Assert.True(gefunden);
        Assert.Equal(UrlaubsStatus.Genehmigt, (await AusDatenbank(id))!.Status);
    }

    [Fact]
    public async Task TF16_AbgelehntenAntragGenehmigen_Liefert409UndStatusBleibt()
    {
        var id = await AntragAnlegen(1, new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 5), UrlaubsStatus.Abgelehnt);
        using var db = _datenbank.NeuerKontext();
        var service = new UrlaubsantragService(db);

        await Assert.ThrowsAsync<KonfliktException>(() => service.GenehmigenAsync(id));

        Assert.Equal(UrlaubsStatus.Abgelehnt, (await AusDatenbank(id))!.Status);
    }

    [Fact]
    public async Task TF19_BeantragtenAntragVerlaengern_WirdGespeichertOhneUeberschneidungMitSichSelbst()
    {
        var id = await AntragAnlegen(1, new DateOnly(2026, 12, 21), new DateOnly(2027, 1, 3), UrlaubsStatus.Beantragt);
        using var db = _datenbank.NeuerKontext();
        var service = new UrlaubsantragService(db);

        var gefunden = await service.UpdateAsync(id, new UrlaubsantragAendernDto
        {
            Startdatum = new DateOnly(2026, 12, 21),
            Enddatum = new DateOnly(2027, 1, 8),
            Kommentar = "verlängert"
        });

        Assert.True(gefunden);
        var gespeichert = (await AusDatenbank(id))!;
        Assert.Equal(new DateOnly(2027, 1, 8), gespeichert.Enddatum);
        Assert.Equal("verlängert", gespeichert.Kommentar);
        Assert.Equal(UrlaubsStatus.Beantragt, gespeichert.Status);
    }

    [Fact]
    public async Task TF20_GenehmigtenAntragAendern_Liefert409UndZeitraumBleibt()
    {
        var id = await AntragAnlegen(1, new DateOnly(2026, 12, 21), new DateOnly(2027, 1, 3), UrlaubsStatus.Genehmigt);
        using var db = _datenbank.NeuerKontext();
        var service = new UrlaubsantragService(db);

        await Assert.ThrowsAsync<KonfliktException>(() => service.UpdateAsync(id, new UrlaubsantragAendernDto
        {
            Startdatum = new DateOnly(2026, 12, 21),
            Enddatum = new DateOnly(2027, 1, 8)
        }));

        var gespeichert = (await AusDatenbank(id))!;
        Assert.Equal(new DateOnly(2026, 12, 21), gespeichert.Startdatum);
        Assert.Equal(new DateOnly(2027, 1, 3), gespeichert.Enddatum);
    }

    [Fact]
    public async Task TF21_GenehmigtenAntragLoeschen_AntragIstEntfernt()
    {
        var id = await AntragAnlegen(1, new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 5), UrlaubsStatus.Genehmigt);
        using var db = _datenbank.NeuerKontext();
        var service = new UrlaubsantragService(db);

        var gefunden = await service.DeleteAsync(id);

        Assert.True(gefunden);
        Assert.Null(await AusDatenbank(id));
    }

    // ---------- Weitere Regeln aus dem Ticket ----------

    [Fact]
    public async Task Erfassen_GueltigerAntrag_IstBeantragtMitNameUndUtcZeitpunkt()
    {
        using var db = _datenbank.NeuerKontext();
        var service = new UrlaubsantragService(db);

        var neu = await service.CreateAsync(Eingabe(2, new DateOnly(2027, 5, 3), new DateOnly(2027, 5, 7)));

        Assert.NotNull(neu);
        Assert.True(neu.Id > 0);
        Assert.Equal(UrlaubsStatus.Beantragt, neu.Status);
        Assert.Equal("Thomas Müller", neu.MitarbeiterName);
        Assert.Equal(DateTimeKind.Utc, neu.ErstelltAm.Kind);
        Assert.NotNull(await AusDatenbank(neu.Id));
    }

    [Fact]
    public async Task Erfassen_UnbekannterMitarbeiter_LiefertNull()
    {
        using var db = _datenbank.NeuerKontext();
        var service = new UrlaubsantragService(db);

        var neu = await service.CreateAsync(Eingabe(999, new DateOnly(2027, 5, 3), new DateOnly(2027, 5, 7)));

        Assert.Null(neu);
    }

    [Fact]
    public async Task Erfassen_UeberschneidungMitAbgelehntemAntrag_IstErlaubt()
    {
        await AntragAnlegen(1, new DateOnly(2027, 7, 5), new DateOnly(2027, 7, 16), UrlaubsStatus.Abgelehnt);
        using var db = _datenbank.NeuerKontext();
        var service = new UrlaubsantragService(db);

        var neu = await service.CreateAsync(Eingabe(1, new DateOnly(2027, 7, 5), new DateOnly(2027, 7, 16)));

        Assert.NotNull(neu);
    }

    [Fact]
    public async Task Erfassen_GleicherZeitraumAndererMitarbeiter_IstErlaubt()
    {
        await AntragAnlegen(1, new DateOnly(2027, 7, 5), new DateOnly(2027, 7, 16), UrlaubsStatus.Genehmigt);
        using var db = _datenbank.NeuerKontext();
        var service = new UrlaubsantragService(db);

        var neu = await service.CreateAsync(Eingabe(2, new DateOnly(2027, 7, 5), new DateOnly(2027, 7, 16)));

        Assert.NotNull(neu);
    }

    [Fact]
    public async Task Erfassen_UeberschneidungMitBeantragtemAntrag_Liefert409()
    {
        await AntragAnlegen(1, new DateOnly(2027, 7, 5), new DateOnly(2027, 7, 16), UrlaubsStatus.Beantragt);
        using var db = _datenbank.NeuerKontext();
        var service = new UrlaubsantragService(db);

        // Der neue Antrag liegt komplett innerhalb des vorhandenen.
        await Assert.ThrowsAsync<KonfliktException>(() =>
            service.CreateAsync(Eingabe(1, new DateOnly(2027, 7, 7), new DateOnly(2027, 7, 8))));
    }

    [Fact]
    public async Task Aendern_EndeVorStart_Liefert400UndZeitraumBleibt()
    {
        var id = await AntragAnlegen(1, new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 5), UrlaubsStatus.Beantragt);
        using var db = _datenbank.NeuerKontext();
        var service = new UrlaubsantragService(db);

        await Assert.ThrowsAsync<EingabeFehlerException>(() => service.UpdateAsync(id, new UrlaubsantragAendernDto
        {
            Startdatum = new DateOnly(2027, 3, 5),
            Enddatum = new DateOnly(2027, 3, 1)
        }));

        Assert.Equal(new DateOnly(2027, 3, 1), (await AusDatenbank(id))!.Startdatum);
    }

    [Fact]
    public async Task Aendern_UeberschneidungMitAnderemAntrag_Liefert409()
    {
        await AntragAnlegen(1, new DateOnly(2027, 1, 11), new DateOnly(2027, 1, 15), UrlaubsStatus.Genehmigt);
        var id = await AntragAnlegen(1, new DateOnly(2026, 12, 21), new DateOnly(2027, 1, 3), UrlaubsStatus.Beantragt);
        using var db = _datenbank.NeuerKontext();
        var service = new UrlaubsantragService(db);

        await Assert.ThrowsAsync<KonfliktException>(() => service.UpdateAsync(id, new UrlaubsantragAendernDto
        {
            Startdatum = new DateOnly(2026, 12, 21),
            Enddatum = new DateOnly(2027, 1, 11)
        }));
    }

    [Fact]
    public async Task Ablehnen_BeantragterAntrag_StatusIstAbgelehnt()
    {
        var id = await AntragAnlegen(1, new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 5), UrlaubsStatus.Beantragt);
        using var db = _datenbank.NeuerKontext();
        var service = new UrlaubsantragService(db);

        Assert.True(await service.AblehnenAsync(id));
        Assert.Equal(UrlaubsStatus.Abgelehnt, (await AusDatenbank(id))!.Status);
    }

    [Fact]
    public async Task Ablehnen_GenehmigterAntrag_Liefert409UndStatusBleibt()
    {
        var id = await AntragAnlegen(1, new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 5), UrlaubsStatus.Genehmigt);
        using var db = _datenbank.NeuerKontext();
        var service = new UrlaubsantragService(db);

        await Assert.ThrowsAsync<KonfliktException>(() => service.AblehnenAsync(id));
        Assert.Equal(UrlaubsStatus.Genehmigt, (await AusDatenbank(id))!.Status);
    }

    [Fact]
    public async Task UnbekannteId_LiefertNullBzwFalse()
    {
        using var db = _datenbank.NeuerKontext();
        var service = new UrlaubsantragService(db);
        var dto = new UrlaubsantragAendernDto { Startdatum = new DateOnly(2027, 3, 1), Enddatum = new DateOnly(2027, 3, 5) };

        Assert.Null(await service.GetByIdAsync(999));
        Assert.False(await service.UpdateAsync(999, dto));
        Assert.False(await service.GenehmigenAsync(999));
        Assert.False(await service.AblehnenAsync(999));
        Assert.False(await service.DeleteAsync(999));
    }

    [Fact]
    public async Task Liste_IstNachStartdatumSortiert_AuchUeberDenJahreswechsel()
    {
        // Als Text dd-MM-yyyy wäre "04-01-2027" kleiner als "21-12-2026"; sortiert werden muss nach dem echten Datum.
        await AntragAnlegen(1, new DateOnly(2027, 1, 4), new DateOnly(2027, 1, 8), UrlaubsStatus.Beantragt);
        await AntragAnlegen(2, new DateOnly(2026, 12, 21), new DateOnly(2026, 12, 23), UrlaubsStatus.Genehmigt);
        await AntragAnlegen(1, new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 9), UrlaubsStatus.Abgelehnt);
        using var db = _datenbank.NeuerKontext();
        var service = new UrlaubsantragService(db);

        var liste = await service.GetAllAsync(mitarbeiterId: null, status: null);

        Assert.Equal(
            [new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 21), new DateOnly(2027, 1, 4)],
            liste.Select(a => a.Startdatum));
    }

    [Fact]
    public async Task Liste_FilterMitarbeiterUndStatus_SindKombinierbar()
    {
        await AntragAnlegen(1, new DateOnly(2027, 1, 4), new DateOnly(2027, 1, 8), UrlaubsStatus.Beantragt);
        var gesucht = await AntragAnlegen(1, new DateOnly(2027, 2, 1), new DateOnly(2027, 2, 5), UrlaubsStatus.Genehmigt);
        await AntragAnlegen(2, new DateOnly(2027, 2, 1), new DateOnly(2027, 2, 5), UrlaubsStatus.Genehmigt);
        using var db = _datenbank.NeuerKontext();
        var service = new UrlaubsantragService(db);

        Assert.Equal(2, (await service.GetAllAsync(mitarbeiterId: 1, status: null)).Count);
        Assert.Equal(2, (await service.GetAllAsync(mitarbeiterId: null, status: UrlaubsStatus.Genehmigt)).Count);
        var beide = await service.GetAllAsync(mitarbeiterId: 1, status: UrlaubsStatus.Genehmigt);
        Assert.Equal(gesucht, Assert.Single(beide).Id);
    }
}
