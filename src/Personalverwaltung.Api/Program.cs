// Einstiegspunkt der Web-API.
// Datenbank, Services und OpenAPI/Swagger kommen in den folgenden Tickets dazu.

var builder = WebApplication.CreateBuilder(args);

// Controller-basierte API (kein Minimal-API): Endpunkte liegen in Controllers/.
builder.Services.AddControllers();

var app = builder.Build();

app.UseHttpsRedirection();

// Verbindet die Routen der Controller (z. B. /api/abteilungen) mit der Anwendung.
app.MapControllers();

app.Run();

// Macht die Klasse Program für die Integrationstests (WebApplicationFactory<Program>) sichtbar.
public partial class Program { }
