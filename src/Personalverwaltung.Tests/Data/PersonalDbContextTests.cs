using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Personalverwaltung.Api.Data;
using Personalverwaltung.Api.Models;
using Personalverwaltung.Shared.Enums;

namespace Personalverwaltung.Tests.Data;

/// <summary>
/// Prüft die Fluent-Konfiguration des PersonalDbContext gegen eine echte SQLite-Datenbank im Arbeitsspeicher:
/// Datumsformat in der Datenbank, Unique-Indizes (R1), RESTRICT (R2) und CASCADE (R3).
/// </summary>
/// <remarks>
/// Jeder Test bekommt eine eigene Datenbank, angelegt mit der echten Migration. Sie enthält deshalb
/// schon die Testdaten (3 Abteilungen, 10 Mitarbeiter, siehe SeedDaten). Die Tests verwenden eigene
/// Namen und E-Mails, die nicht mit diesen Daten kollidieren, und lesen gezielt per Id.
/// Die In-Memory-Datenbank lebt nur, solange die Verbindung offen ist; deshalb wird sie hier
/// einmal geöffnet und am Ende geschlossen.
/// </remarks>
public sealed class PersonalDbContextTests : IDisposable
{
    // "Foreign Keys=True": SQLite prüft Fremdschlüssel nur, wenn das für die Verbindung eingeschaltet ist.
    // EF Core macht das selbst nur, wenn es die Verbindung öffnet; hier öffnet sie der Test.
    private readonly SqliteConnection _verbindung = new("Data Source=:memory:;Foreign Keys=True");

    public PersonalDbContextTests()
    {
        _verbindung.Open();
        using var db = NeuerKontext();
        // Legt die Tabellen über die Migrationen an, genau wie die API beim Start.
        db.Database.Migrate();
    }

    public void Dispose() => _verbindung.Dispose();

    // Neuer Kontext auf derselben Verbindung, damit Tests "frisch" aus der Datenbank lesen.
    private PersonalDbContext NeuerKontext() =>
        new(new DbContextOptionsBuilder<PersonalDbContext>().UseSqlite(_verbindung).Options);

    // Name und E-Mail der Testdaten dieser Klasse; kommen in SeedDaten nicht vor.
    private const string TestAbteilung = "Testabteilung";
    private const string TestEmail = "erika.muster@firma.de";

    // Legt eine eigene Abteilung mit einem Mitarbeiter an und gibt die Id des Mitarbeiters zurück.
    private int LegeMitarbeiterAn()
    {
        using var db = NeuerKontext();
        var abteilung = new Abteilung { Name = TestAbteilung };
        var mitarbeiter = new Mitarbeiter
        {
            Vorname = "Erika",
            Nachname = "Muster",
            Email = TestEmail,
            Eintrittsdatum = new DateOnly(2024, 3, 1),
            Abteilung = abteilung
        };
        db.Mitarbeiter.Add(mitarbeiter);
        db.SaveChanges();
        return mitarbeiter.Id;
    }

    // Liest einen Spaltenwert unverändert als Text aus der Datenbank (ohne EF-Core-Converter).
    private string LeseRohwert(string sql)
    {
        using var befehl = _verbindung.CreateCommand();
        befehl.CommandText = sql;
        return Convert.ToString(befehl.ExecuteScalar()) ?? string.Empty;
    }

    [Fact]
    public void Datumswerte_StehenAlsTextImFormatTagMonatJahr()
    {
        var mitarbeiterId = LegeMitarbeiterAn();
        using (var db = NeuerKontext())
        {
            db.Urlaubsantraege.Add(new Urlaubsantrag
            {
                MitarbeiterId = mitarbeiterId,
                Startdatum = new DateOnly(2026, 12, 21),
                Enddatum = new DateOnly(2027, 1, 3)
            });
            db.SaveChanges();
        }

        Assert.Equal("01-03-2024", LeseRohwert($"SELECT Eintrittsdatum FROM Mitarbeiter WHERE Id = {mitarbeiterId}"));
        Assert.Equal("21-12-2026", LeseRohwert("SELECT Startdatum FROM Urlaubsantrag"));
        Assert.Equal("03-01-2027", LeseRohwert("SELECT Enddatum FROM Urlaubsantrag"));

        // Beim Lesen über EF Core kommt wieder ein DateOnly heraus.
        using var neu = NeuerKontext();
        var antrag = neu.Urlaubsantraege.Single();
        Assert.Equal(new DateOnly(2026, 12, 21), antrag.Startdatum);
        Assert.Equal(new DateOnly(2027, 1, 3), antrag.Enddatum);
    }

    [Fact]
    public void Urlaubsantrag_StatusAlsZahlUndErstelltAmAlsUtc()
    {
        var mitarbeiterId = LegeMitarbeiterAn();
        using (var db = NeuerKontext())
        {
            db.Urlaubsantraege.Add(new Urlaubsantrag
            {
                MitarbeiterId = mitarbeiterId,
                Startdatum = new DateOnly(2026, 12, 7),
                Enddatum = new DateOnly(2026, 12, 11),
                Status = UrlaubsStatus.Genehmigt,
                ErstelltAm = new DateTime(2026, 12, 7, 13, 30, 0, DateTimeKind.Utc)
            });
            db.SaveChanges();
        }

        Assert.Equal("1", LeseRohwert("SELECT Status FROM Urlaubsantrag"));

        using var neu = NeuerKontext();
        var antrag = neu.Urlaubsantraege.Single();
        Assert.Equal(UrlaubsStatus.Genehmigt, antrag.Status);
        Assert.Equal(new DateTime(2026, 12, 7, 13, 30, 0), antrag.ErstelltAm);
        Assert.Equal(DateTimeKind.Utc, antrag.ErstelltAm.Kind);
    }

    [Fact]
    public void ErstelltAm_OrtszeitWirdAlsUtcGespeichert()
    {
        var mitarbeiterId = LegeMitarbeiterAn();
        var ortszeit = new DateTime(2026, 12, 7, 14, 30, 0, DateTimeKind.Local);
        using (var db = NeuerKontext())
        {
            db.Urlaubsantraege.Add(new Urlaubsantrag
            {
                MitarbeiterId = mitarbeiterId,
                Startdatum = new DateOnly(2026, 12, 7),
                Enddatum = new DateOnly(2026, 12, 11),
                ErstelltAm = ortszeit
            });
            db.SaveChanges();
        }

        using var neu = NeuerKontext();
        Assert.Equal(ortszeit.ToUniversalTime(), neu.Urlaubsantraege.Single().ErstelltAm);
    }

    [Fact]
    public void Status_HatInDerDatenbankStandardwertBeantragt()
    {
        var mitarbeiterId = LegeMitarbeiterAn();

        // Einfügen ohne Status-Spalte: Die Datenbank setzt den Standardwert 0.
        using (var befehl = _verbindung.CreateCommand())
        {
            befehl.CommandText =
                "INSERT INTO Urlaubsantrag (MitarbeiterId, Startdatum, Enddatum, ErstelltAm) " +
                $"VALUES ({mitarbeiterId}, '07-12-2026', '11-12-2026', '2026-12-07 13:30:00')";
            befehl.ExecuteNonQuery();
        }

        Assert.Equal("0", LeseRohwert("SELECT Status FROM Urlaubsantrag"));
    }

    [Fact]
    public void DoppelteEmail_WirdVonDerDatenbankAbgelehnt()
    {
        LegeMitarbeiterAn();

        using var db = NeuerKontext();
        var abteilungId = db.Abteilungen.Single(a => a.Name == TestAbteilung).Id;
        db.Mitarbeiter.Add(new Mitarbeiter
        {
            Vorname = "Ben",
            Nachname = "Meier",
            Email = TestEmail,
            Eintrittsdatum = new DateOnly(2025, 1, 1),
            AbteilungId = abteilungId
        });

        Assert.Throws<DbUpdateException>(() => db.SaveChanges());
    }

    [Fact]
    public void DoppelterAbteilungsname_WirdVonDerDatenbankAbgelehnt()
    {
        using var db = NeuerKontext();
        db.Abteilungen.Add(new Abteilung { Name = TestAbteilung });
        db.SaveChanges();

        db.Abteilungen.Add(new Abteilung { Name = TestAbteilung });

        Assert.Throws<DbUpdateException>(() => db.SaveChanges());
    }

    [Fact]
    public void AbteilungMitMitarbeitern_LoeschenWirdVonDerDatenbankAbgelehnt()
    {
        LegeMitarbeiterAn();

        // Direkt per SQL, damit wirklich die Datenbank (ON DELETE RESTRICT) prüft und nicht EF Core.
        using var befehl = _verbindung.CreateCommand();
        befehl.CommandText = $"DELETE FROM Abteilung WHERE Name = '{TestAbteilung}'";

        Assert.Throws<SqliteException>(() => befehl.ExecuteNonQuery());
    }

    [Fact]
    public void MitarbeiterLoeschen_LoeschtSeineUrlaubsantraege()
    {
        var mitarbeiterId = LegeMitarbeiterAn();
        using (var db = NeuerKontext())
        {
            db.Urlaubsantraege.Add(new Urlaubsantrag
            {
                MitarbeiterId = mitarbeiterId,
                Startdatum = new DateOnly(2026, 12, 7),
                Enddatum = new DateOnly(2026, 12, 11)
            });
            db.SaveChanges();
        }

        // Direkt per SQL, damit die Datenbank (ON DELETE CASCADE) die Anträge entfernt.
        using (var befehl = _verbindung.CreateCommand())
        {
            befehl.CommandText = $"DELETE FROM Mitarbeiter WHERE Id = {mitarbeiterId}";
            befehl.ExecuteNonQuery();
        }

        Assert.Equal("0", LeseRohwert("SELECT COUNT(*) FROM Urlaubsantrag"));
    }
}
