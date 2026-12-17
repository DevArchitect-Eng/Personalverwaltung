using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Personalverwaltung.Api.Data;
using Personalverwaltung.Api.Models;
using Personalverwaltung.Shared.Dtos;
using Personalverwaltung.Shared.Enums;

namespace Personalverwaltung.Api.Services;

/// <summary>
/// Setzt die Urlaubs-Funktionen um. Greift direkt auf den DbContext zu (kein Repository-Pattern).
/// </summary>
/// <remarks>
/// Start- und Enddatum stehen in der Datenbank als Text dd-MM-yyyy. Als Text verglichen wäre
/// "01-02-2027" kleiner als "31-12-2026". Deshalb wird nach Datum nie in der SQL-Abfrage sortiert
/// oder verglichen, sondern erst in C# nach dem Laden (dort sind es echte DateOnly-Werte).
/// Filter auf Ids und Status (Zahlen) laufen dagegen in der Datenbank.
/// </remarks>
public class UrlaubsantragService(PersonalDbContext db) : IUrlaubsantragService
{
    public async Task<List<UrlaubsantragDto>> GetAllAsync(int? mitarbeiterId, UrlaubsStatus? status)
    {
        var abfrage = db.Urlaubsantraege.AsNoTracking();

        if (mitarbeiterId is not null)
        {
            abfrage = abfrage.Where(a => a.MitarbeiterId == mitarbeiterId);
        }

        if (status is not null)
        {
            abfrage = abfrage.Where(a => a.Status == status);
        }

        var antraege = await MitNamenLadenAsync(abfrage);

        // Sortierung nach Startdatum in C# (siehe oben); bei gleichem Start nach Id, damit die Reihenfolge fest ist.
        return antraege
            .OrderBy(a => a.Startdatum)
            .ThenBy(a => a.Id)
            .ToList();
    }

    public async Task<UrlaubsantragDto?> GetByIdAsync(int id)
    {
        var antraege = await MitNamenLadenAsync(db.Urlaubsantraege.AsNoTracking().Where(a => a.Id == id));
        return antraege.FirstOrDefault();
    }

    public async Task<UrlaubsantragDto?> CreateAsync(UrlaubsantragErstellenDto dto)
    {
        // [Required] am DTO stellt sicher, dass beide Daten gesetzt sind.
        var start = dto.Startdatum!.Value;
        var ende = dto.Enddatum!.Value;
        PruefeZeitraum(start, ende);

        var mitarbeiter = await db.Mitarbeiter.AsNoTracking().FirstOrDefaultAsync(m => m.Id == dto.MitarbeiterId);
        if (mitarbeiter is null)
        {
            // Der Controller macht daraus 404.
            return null;
        }

        await PruefeUeberschneidungAsync(mitarbeiter.Id, start, ende, eigeneId: null);
        await PruefeResturlaubAsync(mitarbeiter.Id, start, ende);

        var antrag = new Urlaubsantrag
        {
            MitarbeiterId = mitarbeiter.Id,
            Startdatum = start,
            Enddatum = ende,
            Kommentar = dto.Kommentar?.Trim(),
            Status = UrlaubsStatus.Beantragt,
            ErstelltAm = DateTime.UtcNow
        };
        db.Urlaubsantraege.Add(antrag);
        try
        {
            await db.SaveChangesAsync();
        }
        // 787 = SQLITE_CONSTRAINT_FOREIGNKEY: Der Mitarbeiter wurde nach der Prüfung oben gelöscht
        // (zweite Anfrage gleichzeitig). Wie "nicht gefunden" behandeln, damit der Client 404 statt 500 bekommt.
        catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.Sqlite.SqliteException { SqliteExtendedErrorCode: 787 })
        {
            return null;
        }

        return NachDto(antrag, mitarbeiter);
    }

    public async Task<bool> UpdateAsync(int id, UrlaubsantragAendernDto dto)
    {
        var antrag = await db.Urlaubsantraege.FindAsync(id);
        if (antrag is null)
        {
            return false;
        }

        // R6: Ein genehmigter oder abgelehnter Antrag bleibt, wie er ist.
        if (antrag.Status != UrlaubsStatus.Beantragt)
        {
            throw new KonfliktException(
                $"Der Urlaubsantrag kann nicht geändert werden: Er hat bereits den Status {antrag.Status}.");
        }

        var start = dto.Startdatum!.Value;
        var ende = dto.Enddatum!.Value;
        PruefeZeitraum(start, ende);
        // Der Antrag selbst zählt nicht mit, sonst würde er sich beim Verlängern mit sich selbst überschneiden (TF-19).
        await PruefeUeberschneidungAsync(antrag.MitarbeiterId, start, ende, eigeneId: id);
        // Der Antrag selbst zählt hier ebenfalls nicht mit: Er ist noch nicht genehmigt (R7).
        await PruefeResturlaubAsync(antrag.MitarbeiterId, start, ende);

        antrag.Startdatum = start;
        antrag.Enddatum = ende;
        antrag.Kommentar = dto.Kommentar?.Trim();
        await db.SaveChangesAsync();
        return true;
    }

    public Task<bool> GenehmigenAsync(int id) => StatusSetzenAsync(id, UrlaubsStatus.Genehmigt, "genehmigt");

    public Task<bool> AblehnenAsync(int id) => StatusSetzenAsync(id, UrlaubsStatus.Abgelehnt, "abgelehnt");

    public async Task<bool> DeleteAsync(int id)
    {
        var antrag = await db.Urlaubsantraege.FindAsync(id);
        if (antrag is null)
        {
            return false;
        }

        // Löschen ist in jedem Status erlaubt (US-07), z. B. nach einer Fehleingabe.
        db.Urlaubsantraege.Remove(antrag);
        await db.SaveChangesAsync();
        return true;
    }

    /// <summary>
    /// Gemeinsamer Ablauf für Genehmigen und Ablehnen. R6: Nur ein beantragter Antrag darf den Status
    /// wechseln; sonst KonfliktException, und der Status bleibt unverändert (TF-16).
    /// Beim Genehmigen wird außerdem der Resturlaub geprüft (R7).
    /// </summary>
    /// <param name="aktion">"genehmigt" oder "abgelehnt", für die Fehlermeldung.</param>
    private async Task<bool> StatusSetzenAsync(int id, UrlaubsStatus neuerStatus, string aktion)
    {
        var antrag = await db.Urlaubsantraege.FindAsync(id);
        if (antrag is null)
        {
            return false;
        }

        if (antrag.Status != UrlaubsStatus.Beantragt)
        {
            throw new KonfliktException(
                $"Der Urlaubsantrag kann nicht {aktion} werden: Er hat bereits den Status {antrag.Status}.");
        }

        // R7 noch einmal beim Genehmigen: Beantragte Anträge reservieren keine Tage. Mehrere Anträge,
        // die einzeln passen, könnten zusammen sonst mehr Tage verbrauchen, als der Mitarbeiter hat.
        // Reicht der Resturlaub nicht, bleibt der Antrag im Status "Beantragt".
        if (neuerStatus == UrlaubsStatus.Genehmigt)
        {
            await PruefeResturlaubAsync(antrag.MitarbeiterId, antrag.Startdatum, antrag.Enddatum);
        }

        antrag.Status = neuerStatus;
        await db.SaveChangesAsync();
        return true;
    }

    /// <summary>R4: Wirft EingabeFehlerException (400 beim Feld Enddatum), wenn das Ende vor dem Start liegt.</summary>
    private static void PruefeZeitraum(DateOnly start, DateOnly ende)
    {
        if (ende < start)
        {
            throw new EingabeFehlerException(nameof(UrlaubsantragErstellenDto.Enddatum),
                "Das Enddatum darf nicht vor dem Startdatum liegen.");
        }
    }

    /// <summary>
    /// R5: Wirft KonfliktException, wenn sich der Zeitraum mit einem beantragten oder genehmigten Antrag
    /// desselben Mitarbeiters überschneidet. Abgelehnte Anträge zählen nicht.
    /// </summary>
    /// <remarks>
    /// Bewusst in Kauf genommen: Kommen zwei Anfragen für denselben Mitarbeiter fast gleichzeitig an,
    /// können beide die Prüfung bestehen, bevor eine davon gespeichert ist. Eine Datenbankregel dagegen gibt
    /// es nicht (Datumsvergleich auf Text geht nicht). Bei einem einzelnen HR-Anwender ist das kein Problem.
    /// </remarks>
    /// <param name="eigeneId">Beim Ändern die Id des Antrags selbst, damit er nicht mit sich selbst verglichen wird.</param>
    private async Task PruefeUeberschneidungAsync(int mitarbeiterId, DateOnly start, DateOnly ende, int? eigeneId)
    {
        // In der Datenbank nur nach Mitarbeiter und Status filtern (Zahlen), den Datumsvergleich macht C#.
        var vorhandene = await db.Urlaubsantraege
            .AsNoTracking()
            .Where(a => a.MitarbeiterId == mitarbeiterId && a.Status != UrlaubsStatus.Abgelehnt && a.Id != eigeneId)
            .ToListAsync();

        // Zwei Zeiträume überschneiden sich, wenn jeder beginnt, bevor der andere endet (beide Tage inklusive).
        // Beispiel: 21.12.–03.01. und 03.01.–08.01. überschneiden sich am 03.01.
        var ueberschneidung = vorhandene.FirstOrDefault(a => start <= a.Enddatum && a.Startdatum <= ende);
        if (ueberschneidung is not null)
        {
            throw new KonfliktException(
                $"Der Zeitraum überschneidet sich mit dem Urlaubsantrag vom {AlsText(ueberschneidung.Startdatum)} " +
                $"bis {AlsText(ueberschneidung.Enddatum)} (Status {ueberschneidung.Status}).");
        }
    }

    /// <summary>
    /// R7: Wirft KonfliktException, wenn der Zeitraum mehr Werktage hat, als der Mitarbeiter noch
    /// Resturlaub hat. Zum Resturlaub zählen nur genehmigte Anträge (siehe Mitarbeiter.BerechneResturlaub).
    /// </summary>
    /// <remarks>
    /// Wie bei der Überschneidung bewusst in Kauf genommen: Zwei fast gleichzeitige Anfragen können
    /// beide die Prüfung bestehen. Bei einem einzelnen HR-Anwender ist das kein Problem.
    /// </remarks>
    private async Task PruefeResturlaubAsync(int mitarbeiterId, DateOnly start, DateOnly ende)
    {
        // In der Datenbank nur nach dem Status filtern (Zahl), die Werktage rechnet C#.
        var mitarbeiter = await db.Mitarbeiter
            .AsNoTracking()
            .Include(m => m.Urlaubsantraege.Where(a => a.Status == UrlaubsStatus.Genehmigt))
            .FirstOrDefaultAsync(m => m.Id == mitarbeiterId);
        if (mitarbeiter is null)
        {
            // Der Mitarbeiter wurde gerade gelöscht (zweite Anfrage gleichzeitig). Das Speichern
            // danach scheitert ohnehin; hier gibt es nichts mehr zu prüfen.
            return;
        }

        var verfuegbar = mitarbeiter.BerechneResturlaub();
        // Die Werktage-Berechnung des Antrags wiederverwenden, auch für einen noch nicht gespeicherten Zeitraum.
        var beantragt = new Urlaubsantrag { Startdatum = start, Enddatum = ende }.BerechneWerktage();
        if (beantragt > verfuegbar)
        {
            throw new KonfliktException($"Nicht genug Urlaubstage: {verfuegbar} verfügbar, {beantragt} beantragt.");
        }
    }

    /// <summary>
    /// Lädt die Anträge der Abfrage zusammen mit Vor- und Nachname des Mitarbeiters.
    /// Urlaubsantrag hat keine Navigation zum Mitarbeiter (Klassendiagramm), deshalb ein join über die MitarbeiterId.
    /// </summary>
    private async Task<List<UrlaubsantragDto>> MitNamenLadenAsync(IQueryable<Urlaubsantrag> abfrage)
    {
        var zeilen = await (from a in abfrage
                            join m in db.Mitarbeiter on a.MitarbeiterId equals m.Id
                            select new { Antrag = a, Mitarbeiter = m })
            .ToListAsync();

        // Die Umwandlung ins DTO läuft in C#, weil BerechneWerktage() nicht in SQL übersetzt werden kann.
        return zeilen.Select(z => NachDto(z.Antrag, z.Mitarbeiter)).ToList();
    }

    /// <summary>Baut das DTO für die Antwort: Mitarbeitername ("Vorname Nachname") und Werktage dazu.</summary>
    private static UrlaubsantragDto NachDto(Urlaubsantrag antrag, Mitarbeiter mitarbeiter) => new()
    {
        Id = antrag.Id,
        MitarbeiterId = antrag.MitarbeiterId,
        MitarbeiterName = $"{mitarbeiter.Vorname} {mitarbeiter.Nachname}",
        Startdatum = antrag.Startdatum,
        Enddatum = antrag.Enddatum,
        Kommentar = antrag.Kommentar,
        Status = antrag.Status,
        ErstelltAm = antrag.ErstelltAm,
        Werktage = antrag.BerechneWerktage()
    };

    /// <summary>Datum im Format der Anwendung (dd-MM-yyyy) für Fehlermeldungen.</summary>
    private static string AlsText(DateOnly datum) => datum.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture);
}
