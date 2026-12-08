using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Personalverwaltung.Api.Data;

namespace Personalverwaltung.Tests.Services;

/// <summary>
/// Eigene SQLite-Datenbank im Arbeitsspeicher für die Unit-Tests der Services.
/// Jede Testklasse legt pro Test eine neue Instanz an, die Tests beeinflussen sich also nicht.
/// </summary>
/// <remarks>
/// Das Schema wird mit der echten Migration angelegt (wie beim Start der API). Die Datenbank enthält
/// deshalb auch die Testdaten aus SeedDaten (3 Abteilungen, 10 Mitarbeiter).
/// Die In-Memory-Datenbank lebt nur, solange die Verbindung offen ist; deshalb bleibt sie bis
/// Dispose() geöffnet.
/// </remarks>
public sealed class TestDatenbank : IDisposable
{
    // "Foreign Keys=True": SQLite prüft Fremdschlüssel nur, wenn das für die Verbindung eingeschaltet ist.
    private readonly SqliteConnection _verbindung = new("Data Source=:memory:;Foreign Keys=True");

    public TestDatenbank()
    {
        _verbindung.Open();
        using var db = NeuerKontext();
        db.Database.Migrate();
    }

    /// <summary>
    /// Neuer DbContext auf derselben Datenbank. Für Prüfungen nach einer Aktion einen neuen
    /// Kontext nehmen, damit wirklich aus der Datenbank gelesen wird und nicht aus dem Cache von EF Core.
    /// </summary>
    public PersonalDbContext NeuerKontext() =>
        new(new DbContextOptionsBuilder<PersonalDbContext>().UseSqlite(_verbindung).Options);

    public void Dispose() => _verbindung.Dispose();
}
