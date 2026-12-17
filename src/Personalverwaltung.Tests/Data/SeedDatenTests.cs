using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Personalverwaltung.Api.Data;

namespace Personalverwaltung.Tests.Data;

/// <summary>
/// Prüft die erste Migration samt Testdaten (TS-01): Eine neu per Migrate() angelegte Datenbank
/// enthält 3 Abteilungen und 10 Mitarbeiter mit je 30 Urlaubstagen, und das Modell passt zur letzten
/// Migration. Außerdem: Eine bestehende Datenbank lässt sich auf die Spalte Urlaubstage (R7) migrieren.
/// </summary>
public sealed class SeedDatenTests : IDisposable
{
    // Eigene SQLite-Datenbank im Arbeitsspeicher; lebt, solange die Verbindung offen ist.
    private readonly SqliteConnection _verbindung = new("Data Source=:memory:");
    private readonly PersonalDbContext _db;

    public SeedDatenTests()
    {
        _verbindung.Open();
        _db = new PersonalDbContext(new DbContextOptionsBuilder<PersonalDbContext>().UseSqlite(_verbindung).Options);
        // Wie beim Start der API: alle Migrationen inklusive Testdaten einspielen.
        _db.Database.Migrate();
    }

    public void Dispose()
    {
        _db.Dispose();
        _verbindung.Dispose();
    }

    [Fact]
    public void Migration_LegtDreiAbteilungenUndZehnMitarbeiterAn()
    {
        Assert.Equal(3, _db.Abteilungen.Count());
        Assert.Equal(10, _db.Mitarbeiter.Count());
    }

    [Fact]
    public void Testdaten_JedeAbteilungHatMitarbeiter()
    {
        // "Über alle drei Abteilungen verteilt": keine Abteilung ist leer.
        Assert.All(_db.Abteilungen.Include(a => a.Mitarbeiter).ToList(),
            abteilung => Assert.NotEmpty(abteilung.Mitarbeiter));
    }

    [Fact]
    public void Testdaten_EnthaltenMitarbeiterMueller()
    {
        // Damit die Suche „mül“ (TF-10) auch manuell ein Ergebnis liefert.
        Assert.Contains(_db.Mitarbeiter.ToList(), m => m.Nachname == "Müller");
    }

    [Fact]
    public void Testdaten_JederMitarbeiterHat30Urlaubstage()
    {
        Assert.All(_db.Mitarbeiter.ToList(), m => Assert.Equal(SeedDaten.StartUrlaubstage, m.Urlaubstage));
    }

    [Fact]
    public void BestehendeDatenbank_LaesstSichMigrieren_VorhandeneMitarbeiterBekommen30Urlaubstage()
    {
        // Eigene Datenbank, die nur bis zur ersten Migration angelegt wird: So sah personal.db vor R7 aus.
        using var verbindung = new SqliteConnection("Data Source=:memory:");
        verbindung.Open();
        using var db = new PersonalDbContext(new DbContextOptionsBuilder<PersonalDbContext>().UseSqlite(verbindung).Options);
        var migrator = db.GetService<IMigrator>();
        migrator.Migrate("20261208103513_InitialCreate");

        // Ein selbst angelegter Mitarbeiter (nicht aus dem Seed). Per SQL, weil das Modell die Spalte
        // Urlaubstage schon kennt, die Tabelle sie in diesem Stand aber noch nicht hat.
        db.Database.ExecuteSql($"INSERT INTO Mitarbeiter (Vorname, Nachname, Email, Eintrittsdatum, AbteilungId) VALUES ('Alt', 'Bestand', 'alt.bestand@firma.de', '01-01-2020', 1)");

        // Jetzt die restlichen Migrationen einspielen, wie beim nächsten Start der API.
        db.Database.Migrate();

        var alt = db.Mitarbeiter.Single(m => m.Email == "alt.bestand@firma.de");
        Assert.Equal(30, alt.Urlaubstage);
        Assert.Equal(11, db.Mitarbeiter.Count());
    }

    [Fact]
    public void Modell_HatKeineAenderungenOhneMigration()
    {
        // Schlägt fehl, wenn Entitäten, Konfiguration oder Testdaten geändert wurden,
        // ohne eine neue Migration zu erzeugen (dotnet ef migrations add ...).
        Assert.False(_db.Database.HasPendingModelChanges());
    }
}
