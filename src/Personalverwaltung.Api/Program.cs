// Einstiegspunkt der Web-API.
// OpenAPI/Swagger kommt in einem folgenden Ticket dazu.

using Microsoft.EntityFrameworkCore;
using Personalverwaltung.Api.Data;
using Personalverwaltung.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Controller-basierte API (kein Minimal-API): Endpunkte liegen in Controllers/.
builder.Services.AddControllers();

// Datenbankkontext mit SQLite. Der Connection-String steht in appsettings.json
// unter ConnectionStrings:PersonalDb ("Data Source=personal.db").
var connectionString = builder.Configuration.GetConnectionString("PersonalDb")
    ?? throw new InvalidOperationException("Connection-String 'PersonalDb' fehlt in appsettings.json.");
builder.Services.AddDbContext<PersonalDbContext>(options => options.UseSqlite(connectionString));

// Services: pro Anfrage eine Instanz (wie der DbContext). Die Controller bekommen sie per Konstruktor.
builder.Services.AddScoped<IAbteilungService, AbteilungService>();
builder.Services.AddScoped<IMitarbeiterService, MitarbeiterService>();
builder.Services.AddScoped<IUrlaubsantragService, UrlaubsantragService>();

var app = builder.Build();

// Datenbank beim Start anlegen bzw. auf den neuesten Stand bringen (TS-01):
// Migrate() spielt alle noch fehlenden Migrationen aus Data/Migrations ein, inklusive der
// Testdaten. Fehlt personal.db (z. B. nach dem Löschen), wird sie dabei neu erzeugt.
// Der DbContext ist "scoped" (einer pro Anfrage), deshalb hier ein eigener Scope.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PersonalDbContext>();
    db.Database.Migrate();
}

app.UseHttpsRedirection();

// Verbindet die Routen der Controller (z. B. /api/abteilungen) mit der Anwendung.
app.MapControllers();

app.Run();

// Macht die Klasse Program für die Integrationstests (WebApplicationFactory<Program>) sichtbar.
public partial class Program { }
