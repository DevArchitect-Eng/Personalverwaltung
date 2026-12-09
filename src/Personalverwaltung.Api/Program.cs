// Einstiegspunkt der Web-API.

using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Personalverwaltung.Api.Data;
using Personalverwaltung.Api.Services;
using Personalverwaltung.Shared.Json;

var builder = WebApplication.CreateBuilder(args);

// Controller-basierte API (kein Minimal-API): Endpunkte liegen in Controllers/.
// Der DateOnlyJsonConverter aus Shared sorgt dafür, dass Datumswerte im JSON als dd-MM-yyyy
// gelesen und geschrieben werden (z. B. "21-12-2026") statt im Standardformat yyyy-MM-dd.
// Der WPF-Client muss denselben Converter in seinem ApiClient registrieren (#11), damit beide
// Seiten dasselbe Format sprechen. Sonst lehnt die API seine Datumswerte mit 400 ab.
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new DateOnlyJsonConverter()));

// Datenbankkontext mit SQLite. Der Connection-String steht in appsettings.json
// unter ConnectionStrings:PersonalDb ("Data Source=personal.db").
var connectionString = builder.Configuration.GetConnectionString("PersonalDb")
    ?? throw new InvalidOperationException("Connection-String 'PersonalDb' fehlt in appsettings.json.");
builder.Services.AddDbContext<PersonalDbContext>(options => options.UseSqlite(connectionString));

// Services: pro Anfrage eine Instanz (wie der DbContext). Die Controller bekommen sie per Konstruktor.
builder.Services.AddScoped<IAbteilungService, AbteilungService>();
builder.Services.AddScoped<IMitarbeiterService, MitarbeiterService>();
builder.Services.AddScoped<IUrlaubsantragService, UrlaubsantragService>();

// OpenAPI-Beschreibung der Schnittstelle (TS-02, Kapitel 8.1). Sie wird aus den Controllern und
// ihren [ProducesResponseType]-Attributen erzeugt und unten unter /openapi/v1.json bereitgestellt.
builder.Services.AddOpenApi(options =>
{
    // Ein "Schema-Transformer" darf die erzeugte Beschreibung eines Datentyps nachträglich ändern.
    // Ohne ihn stünde DateOnly als Standard-Datum (format "date", also yyyy-MM-dd) in der
    // Beschreibung, und Swagger würde "2026-12-21" als Beispiel vorschlagen. Das lehnt die API
    // aber mit 400 ab, weil sie dd-MM-yyyy erwartet (DateOnlyJsonConverter, Kapitel 8.1).
    // Muster und Beispiel dienen nur der Anzeige; geprüft wird das Datum weiterhin vom Converter.
    options.AddSchemaTransformer((schema, context, cancellationToken) =>
    {
        var typ = context.JsonTypeInfo.Type;
        if (typ == typeof(DateOnly) || typ == typeof(DateOnly?))
        {
            schema.Format = null;                             // kein ISO-Datum mehr
            schema.Pattern = @"^\d{2}-\d{2}-\d{4}$";           // Tag-Monat-Jahr mit Bindestrichen
            schema.Description = "Datum im Format dd-MM-yyyy";
            schema.Examples = [JsonValue.Create("21-12-2026")]; // Beispielwert in Swagger
        }
        return Task.CompletedTask;
    });
});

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

// OpenAPI und Swagger UI nur in der Entwicklung (launchSettings.json setzt Development).
// Im Betrieb soll die API ihre Beschreibung nicht nach außen zeigen.
if (app.Environment.IsDevelopment())
{
    // Liefert die OpenAPI-Beschreibung als JSON unter /openapi/v1.json.
    app.MapOpenApi();

    // Swagger UI unter /swagger: liest /openapi/v1.json und zeigt alle Endpunkte mit "Try it out" an.
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Personalverwaltung API v1"));
}

app.UseHttpsRedirection();

// Verbindet die Routen der Controller (z. B. /api/abteilungen) mit der Anwendung.
app.MapControllers();

app.Run();

// Macht die Klasse Program für die Integrationstests (WebApplicationFactory<Program>) sichtbar.
public partial class Program { }
