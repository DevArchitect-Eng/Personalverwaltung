using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace Personalverwaltung.Tests.Api;

/// <summary>
/// Startet die echte API im Test (ohne Webserver), aber mit einer eigenen SQLite-Datenbank
/// im Arbeitsspeicher statt personal.db. Jeder Test legt eine eigene Factory an und bekommt
/// damit eine eigene, frische Datenbank.
/// </summary>
/// <remarks>
/// Der Connection-String wird über die Einstellung ConnectionStrings:PersonalDb ersetzt, die
/// Program.cs ohnehin ausliest. "Mode=Memory;Cache=Shared" mit eindeutigem Namen: Alle Verbindungen
/// der API sehen dieselbe Datenbank. Sie existiert, solange mindestens eine Verbindung offen ist;
/// deshalb hält die Factory selbst eine Verbindung bis Dispose offen.
/// Program.cs legt beim Start das Schema per Migrate() an, inklusive der Seed-Daten.
/// </remarks>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString = $"Data Source=Test-{Guid.NewGuid()};Mode=Memory;Cache=Shared";
    private readonly SqliteConnection _offenHalten;

    public ApiFactory()
    {
        _offenHalten = new SqliteConnection(_connectionString);
        _offenHalten.Open();
    }

    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:PersonalDb", _connectionString);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _offenHalten.Dispose();
        }
    }
}
