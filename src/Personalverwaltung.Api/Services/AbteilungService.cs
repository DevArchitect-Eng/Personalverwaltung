using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Personalverwaltung.Api.Data;
using Personalverwaltung.Api.Models;
using Personalverwaltung.Shared.Dtos;

namespace Personalverwaltung.Api.Services;

/// <summary>
/// Setzt die Abteilungs-Funktionen um. Greift direkt auf den DbContext zu (kein Repository-Pattern).
/// </summary>
public class AbteilungService(PersonalDbContext db) : IAbteilungService
{
    /// <summary>Vergleicht Namen nach deutschen Regeln, ohne Groß-/Kleinschreibung.</summary>
    private static readonly StringComparer DeutscherVergleich =
        StringComparer.Create(CultureInfo.GetCultureInfo("de-DE"), ignoreCase: true);

    public async Task<List<AbteilungDto>> GetAllAsync()
    {
        // Die Mitarbeiter werden von der Datenbank gezählt (COUNT), nicht einzeln geladen.
        var abteilungen = await db.Abteilungen
            .AsNoTracking()
            .Select(a => new AbteilungDto { Id = a.Id, Name = a.Name, AnzahlMitarbeiter = a.Mitarbeiter.Count })
            .ToListAsync();

        // Sortiert wird in C#: SQLite würde "Zentrale" vor "buchhaltung" einsortieren (Groß-/Kleinschreibung).
        // Feste deutsche Sortierregeln, damit die Reihenfolge (z. B. bei Umlauten) nicht vom Server-PC abhängt.
        return abteilungen.OrderBy(a => a.Name, DeutscherVergleich).ToList();
    }

    public async Task<AbteilungDto?> GetByIdAsync(int id)
    {
        return await db.Abteilungen
            .AsNoTracking()
            .Where(a => a.Id == id)
            .Select(a => new AbteilungDto { Id = a.Id, Name = a.Name, AnzahlMitarbeiter = a.Mitarbeiter.Count })
            .FirstOrDefaultAsync();
    }

    public async Task<AbteilungDto> CreateAsync(AbteilungSpeichernDto dto)
    {
        var name = dto.Name.Trim();
        await PruefeNameFreiAsync(name, eigeneId: null);

        var abteilung = new Abteilung { Name = name };
        db.Abteilungen.Add(abteilung);
        await SpeichernAsync($"Eine Abteilung mit dem Namen '{name}' gibt es bereits.");

        // Eine neue Abteilung hat noch keine Mitarbeiter.
        return new AbteilungDto { Id = abteilung.Id, Name = abteilung.Name, AnzahlMitarbeiter = 0 };
    }

    public async Task<bool> UpdateAsync(int id, AbteilungSpeichernDto dto)
    {
        var abteilung = await db.Abteilungen.FindAsync(id);
        if (abteilung is null)
        {
            return false;
        }

        var name = dto.Name.Trim();
        // Die Abteilung selbst zählt nicht mit: nur die Schreibweise ändern ("vertrieb" -> "Vertrieb") ist erlaubt.
        await PruefeNameFreiAsync(name, eigeneId: id);

        abteilung.Name = name;
        await SpeichernAsync($"Eine Abteilung mit dem Namen '{name}' gibt es bereits.");
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var abteilung = await db.Abteilungen.FindAsync(id);
        if (abteilung is null)
        {
            return false;
        }

        // R2: Mit Mitarbeitern darf die Abteilung nicht gelöscht werden. Die Datenbank würde das mit
        // ON DELETE RESTRICT auch verhindern, hier kommt aber eine verständliche Meldung heraus.
        var anzahl = await db.Mitarbeiter.CountAsync(m => m.AbteilungId == id);
        if (anzahl > 0)
        {
            var meldung = anzahl == 1
                ? $"Die Abteilung '{abteilung.Name}' kann nicht gelöscht werden: Es ist noch 1 Mitarbeiter zugeordnet."
                : $"Die Abteilung '{abteilung.Name}' kann nicht gelöscht werden: Es sind noch {anzahl} Mitarbeiter zugeordnet.";
            throw new KonfliktException(meldung);
        }

        db.Abteilungen.Remove(abteilung);
        await SpeichernAsync($"Die Abteilung '{abteilung.Name}' kann nicht gelöscht werden: Es sind noch Mitarbeiter zugeordnet.");
        return true;
    }

    /// <summary>
    /// R1: Wirft KonfliktException, wenn schon eine andere Abteilung so heißt.
    /// Der Vergleich ignoriert Groß-/Kleinschreibung. Das geht nicht über den Unique-Index
    /// (der unterscheidet sie in SQLite), deshalb werden die Namen geladen und in C# verglichen.
    /// Es gibt nur wenige Abteilungen, das ist schnell genug.
    /// </summary>
    private async Task PruefeNameFreiAsync(string name, int? eigeneId)
    {
        var vorhandene = await db.Abteilungen
            .AsNoTracking()
            .Select(a => new { a.Id, a.Name })
            .ToListAsync();

        var vergeben = vorhandene.Any(a =>
            a.Id != eigeneId && string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase));
        if (vergeben)
        {
            throw new KonfliktException($"Eine Abteilung mit dem Namen '{name}' gibt es bereits.");
        }
    }

    /// <summary>
    /// Speichert die Änderungen. Greifen zwei Anfragen gleichzeitig zu, kann die Prüfung oben
    /// durchrutschen; dann lehnt die Datenbank selbst ab (Unique-Index bzw. ON DELETE RESTRICT).
    /// Diesen Fehler setzen wir in eine KonfliktException um, damit der Client 409 statt 500 bekommt.
    /// </summary>
    private async Task SpeichernAsync(string meldungBeiKonflikt)
    {
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            throw new KonfliktException(meldungBeiKonflikt);
        }
    }
}
