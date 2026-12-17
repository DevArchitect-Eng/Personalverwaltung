using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Personalverwaltung.Api.Data;
using Personalverwaltung.Api.Models;
using Personalverwaltung.Shared.Dtos;
using Personalverwaltung.Shared.Enums;

namespace Personalverwaltung.Api.Services;

/// <summary>
/// Setzt die Mitarbeiter-Funktionen um. Greift direkt auf den DbContext zu (kein Repository-Pattern).
/// </summary>
public class MitarbeiterService(PersonalDbContext db) : IMitarbeiterService
{
    /// <summary>Vergleicht Namen nach deutschen Regeln, ohne Groß-/Kleinschreibung.</summary>
    private static readonly CultureInfo Deutsch = CultureInfo.GetCultureInfo("de-DE");

    private static readonly StringComparer DeutscherVergleich = StringComparer.Create(Deutsch, ignoreCase: true);

    public async Task<List<MitarbeiterDto>> GetAllAsync(string? suche, int? abteilungId)
    {
        var abfrage = MitDatenFuerDtoLaden();

        // Der Abteilungsfilter läuft in der Datenbank: Ids vergleicht SQLite problemlos.
        if (abteilungId is not null)
        {
            abfrage = abfrage.Where(m => m.AbteilungId == abteilungId);
        }

        // Umwandlung ins DTO in C#, weil der Resturlaub (BerechneResturlaub) nicht in SQL geht.
        var mitarbeiter = (await abfrage.ToListAsync())
            .Select(NachDto)
            .ToList();

        // Suche und Sortierung in C#: SQLite wandelt in LIKE/lower() nur ASCII-Buchstaben um,
        // "MÜL" würde "Müller" also nicht finden. Bei wenigen tausend Mitarbeitern ist das schnell genug.
        // Die Vergleiche sind kultur-abhängig fest auf Deutsch, damit das Ergebnis nicht vom Server-PC abhängt.
        if (!string.IsNullOrWhiteSpace(suche))
        {
            var text = suche.Trim();
            mitarbeiter = mitarbeiter
                .Where(m => Deutsch.CompareInfo.IndexOf(m.Vorname, text, CompareOptions.IgnoreCase) >= 0
                         || Deutsch.CompareInfo.IndexOf(m.Nachname, text, CompareOptions.IgnoreCase) >= 0)
                .ToList();
        }

        return mitarbeiter
            .OrderBy(m => m.Nachname, DeutscherVergleich)
            .ThenBy(m => m.Vorname, DeutscherVergleich)
            .ToList();
    }

    public async Task<MitarbeiterDto?> GetByIdAsync(int id)
    {
        var mitarbeiter = await MitDatenFuerDtoLaden().FirstOrDefaultAsync(m => m.Id == id);
        return mitarbeiter is null ? null : NachDto(mitarbeiter);
    }

    public async Task<MitarbeiterDto> CreateAsync(MitarbeiterSpeichernDto dto)
    {
        var abteilung = await LadeAbteilungAsync(dto.AbteilungId);
        var email = dto.Email.Trim();
        await PruefeEmailFreiAsync(email, eigeneId: null);

        var mitarbeiter = new Mitarbeiter { AbteilungId = abteilung.Id };
        Uebernehmen(mitarbeiter, dto, email);
        db.Mitarbeiter.Add(mitarbeiter);
        await SpeichernAsync(email);

        return new MitarbeiterDto
        {
            Id = mitarbeiter.Id,
            Vorname = mitarbeiter.Vorname,
            Nachname = mitarbeiter.Nachname,
            Email = mitarbeiter.Email,
            Position = mitarbeiter.Position,
            Eintrittsdatum = mitarbeiter.Eintrittsdatum,
            Urlaubstage = mitarbeiter.Urlaubstage,
            // Ein neuer Mitarbeiter hat noch keine Anträge: Alle Urlaubstage sind noch frei.
            Resturlaub = mitarbeiter.Urlaubstage,
            AbteilungId = abteilung.Id,
            AbteilungName = abteilung.Name
        };
    }

    public async Task<bool> UpdateAsync(int id, MitarbeiterSpeichernDto dto)
    {
        // Die genehmigten Anträge werden mitgeladen, um die Urlaubstage prüfen zu können (R7).
        // Den Status filtert die Datenbank (Zahl), die Werktage rechnet C#.
        var mitarbeiter = await db.Mitarbeiter
            .Include(m => m.Urlaubsantraege.Where(a => a.Status == UrlaubsStatus.Genehmigt))
            .FirstOrDefaultAsync(m => m.Id == id);
        if (mitarbeiter is null)
        {
            return false;
        }

        var abteilung = await LadeAbteilungAsync(dto.AbteilungId);
        var email = dto.Email.Trim();
        // Der Mitarbeiter selbst zählt nicht mit: Er darf seine eigene E-Mail behalten.
        await PruefeEmailFreiAsync(email, eigeneId: id);
        PruefeUrlaubstage(mitarbeiter, dto.Urlaubstage!.Value);

        Uebernehmen(mitarbeiter, dto, email);
        mitarbeiter.AbteilungId = abteilung.Id;
        await SpeichernAsync(email);
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var mitarbeiter = await db.Mitarbeiter.FindAsync(id);
        if (mitarbeiter is null)
        {
            return false;
        }

        // R3: Die Urlaubsanträge werden von der Datenbank mitgelöscht (ON DELETE CASCADE).
        db.Mitarbeiter.Remove(mitarbeiter);
        await db.SaveChangesAsync();
        return true;
    }

    /// <summary>Kopiert die Eingaben aus dem DTO in den Mitarbeiter (ohne die Abteilung).</summary>
    private static void Uebernehmen(Mitarbeiter mitarbeiter, MitarbeiterSpeichernDto dto, string email)
    {
        mitarbeiter.Vorname = dto.Vorname.Trim();
        mitarbeiter.Nachname = dto.Nachname.Trim();
        mitarbeiter.Email = email;
        mitarbeiter.Position = dto.Position?.Trim();
        // [Required] am DTO stellt sicher, dass das Datum gesetzt ist.
        mitarbeiter.Eintrittsdatum = dto.Eintrittsdatum!.Value;
        // Auch die Urlaubstage sind durch [Required] immer gesetzt.
        mitarbeiter.Urlaubstage = dto.Urlaubstage!.Value;
    }

    /// <summary>
    /// R7: Wirft KonfliktException, wenn die Urlaubstage gesenkt werden und dann kleiner sind als die
    /// schon genehmigten Tage. Der Resturlaub würde sonst negativ. Die genehmigten Anträge müssen geladen sein.
    /// </summary>
    /// <remarks>
    /// Nur beim Senken prüfen: Stammt der Mitarbeiter aus einer Datenbank von vor R7, kann er schon mehr
    /// genehmigte Tage haben als Urlaubstage. Er soll trotzdem z. B. eine neue Position bekommen können.
    /// </remarks>
    private static void PruefeUrlaubstage(Mitarbeiter mitarbeiter, int neueUrlaubstage)
    {
        if (neueUrlaubstage >= mitarbeiter.Urlaubstage)
        {
            return;
        }

        // Genehmigte Tage = bisherige Urlaubstage minus bisheriger Resturlaub.
        var genehmigteTage = mitarbeiter.Urlaubstage - mitarbeiter.BerechneResturlaub();
        if (neueUrlaubstage < genehmigteTage)
        {
            throw new KonfliktException(
                $"Die Urlaubstage können nicht auf {neueUrlaubstage} gesenkt werden: " +
                $"Es sind bereits {genehmigteTage} Tage genehmigt.");
        }
    }

    /// <summary>
    /// Abfrage auf die Mitarbeiter mit allem, was <see cref="NachDto"/> braucht:
    /// die Abteilung (für den Namen) und die genehmigten Anträge (für den Resturlaub, R7).
    /// Nur nach dem Status wird in der Datenbank gefiltert (Zahl), die Werktage rechnet C#.
    /// </summary>
    private IQueryable<Mitarbeiter> MitDatenFuerDtoLaden() =>
        db.Mitarbeiter
            .AsNoTracking()
            .Include(m => m.Abteilung)
            .Include(m => m.Urlaubsantraege.Where(a => a.Status == UrlaubsStatus.Genehmigt));

    /// <summary>
    /// Baut das DTO für die Antwort: Abteilungsname und berechneter Resturlaub dazu.
    /// Abteilung und genehmigte Anträge müssen geladen sein.
    /// </summary>
    private static MitarbeiterDto NachDto(Mitarbeiter mitarbeiter) => new()
    {
        Id = mitarbeiter.Id,
        Vorname = mitarbeiter.Vorname,
        Nachname = mitarbeiter.Nachname,
        Email = mitarbeiter.Email,
        Position = mitarbeiter.Position,
        Eintrittsdatum = mitarbeiter.Eintrittsdatum,
        Urlaubstage = mitarbeiter.Urlaubstage,
        Resturlaub = mitarbeiter.BerechneResturlaub(),
        AbteilungId = mitarbeiter.AbteilungId,
        AbteilungName = mitarbeiter.Abteilung.Name
    };

    /// <summary>
    /// Lädt die Abteilung oder wirft EingabeFehlerException (400 beim Feld AbteilungId).
    /// Ohne diese Prüfung gäbe es beim Speichern eine Fremdschlüssel-Exception (500).
    /// </summary>
    private async Task<Abteilung> LadeAbteilungAsync(int abteilungId)
    {
        var abteilung = await db.Abteilungen.AsNoTracking().FirstOrDefaultAsync(a => a.Id == abteilungId);
        return abteilung
            ?? throw new EingabeFehlerException(nameof(MitarbeiterSpeichernDto.AbteilungId),
                $"Es gibt keine Abteilung mit der Id {abteilungId}.");
    }

    /// <summary>
    /// R1: Wirft KonfliktException, wenn schon ein anderer Mitarbeiter diese E-Mail hat.
    /// Der Vergleich ignoriert Groß-/Kleinschreibung. Das geht nicht über den Unique-Index
    /// (der unterscheidet sie in SQLite), deshalb werden die E-Mails geladen und in C# verglichen.
    /// </summary>
    private async Task PruefeEmailFreiAsync(string email, int? eigeneId)
    {
        var vorhandene = await db.Mitarbeiter
            .AsNoTracking()
            .Select(m => new { m.Id, m.Email })
            .ToListAsync();

        var vergeben = vorhandene.Any(m =>
            m.Id != eigeneId && string.Equals(m.Email, email, StringComparison.OrdinalIgnoreCase));
        if (vergeben)
        {
            throw new KonfliktException($"Einen Mitarbeiter mit der E-Mail '{email}' gibt es bereits.");
        }
    }

    /// <summary>
    /// Speichert die Änderungen. Greifen zwei Anfragen gleichzeitig zu, kann die Prüfung oben
    /// durchrutschen; dann lehnt der Unique-Index der Datenbank ab. Das setzen wir in eine
    /// KonfliktException um, damit der Client 409 statt 500 bekommt.
    /// </summary>
    private async Task SpeichernAsync(string email)
    {
        try
        {
            await db.SaveChangesAsync();
        }
        // 2067 = SQLITE_CONSTRAINT_UNIQUE: nur eine doppelte E-Mail ist ein Konflikt.
        // Andere Datenbankfehler (z. B. Abteilung inzwischen gelöscht) bleiben ein 500.
        catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.Sqlite.SqliteException { SqliteExtendedErrorCode: 2067 })
        {
            throw new KonfliktException($"Einen Mitarbeiter mit der E-Mail '{email}' gibt es bereits.");
        }
    }
}
