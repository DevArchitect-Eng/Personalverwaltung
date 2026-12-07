// Einstiegspunkt der Web-API.
// Services und OpenAPI/Swagger kommen in den folgenden Tickets dazu.

using Microsoft.EntityFrameworkCore;
using Personalverwaltung.Api.Data;

var builder = WebApplication.CreateBuilder(args);

// Controller-basierte API (kein Minimal-API): Endpunkte liegen in Controllers/.
builder.Services.AddControllers();

// Datenbankkontext mit SQLite. Der Connection-String steht in appsettings.json
// unter ConnectionStrings:PersonalDb ("Data Source=personal.db").
var connectionString = builder.Configuration.GetConnectionString("PersonalDb")
    ?? throw new InvalidOperationException("Connection-String 'PersonalDb' fehlt in appsettings.json.");
builder.Services.AddDbContext<PersonalDbContext>(options => options.UseSqlite(connectionString));

var app = builder.Build();

app.UseHttpsRedirection();

// Verbindet die Routen der Controller (z. B. /api/abteilungen) mit der Anwendung.
app.MapControllers();

app.Run();

// Macht die Klasse Program für die Integrationstests (WebApplicationFactory<Program>) sichtbar.
public partial class Program { }
