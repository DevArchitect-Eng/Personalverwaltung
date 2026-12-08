using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Personalverwaltung.Api.Models;
using Personalverwaltung.Shared.Enums;

namespace Personalverwaltung.Api.Data;

/// <summary>
/// Datenbankkontext der API: verbindet die Entitäten mit den Tabellen in personal.db (SQLite).
/// Die Services greifen direkt über diesen Kontext auf die Daten zu (kein Repository-Pattern).
/// </summary>
/// <remarks>
/// Pflichtfelder, Längen, Unique-Indizes und Löschverhalten werden hier per Fluent API festgelegt,
/// damit die Regeln R1–R3 (Kapitel 6.3) auch in der Datenbank selbst abgesichert sind (NF-07).
/// </remarks>
public class PersonalDbContext(DbContextOptions<PersonalDbContext> options) : DbContext(options)
{
    /// <summary>Format, in dem Datumswerte als Text gespeichert werden (wie in JSON und Oberfläche).</summary>
    private const string Datumsformat = "dd-MM-yyyy";

    /// <summary>
    /// Wandelt DateOnly beim Speichern in Text "dd-MM-yyyy" um und beim Lesen zurück.
    /// InvariantCulture sorgt dafür, dass das Ergebnis nicht von den Spracheinstellungen des PCs abhängt.
    /// Achtung: Als Text lassen sich diese Werte nicht chronologisch vergleichen oder sortieren
    /// ("03-01-2027" ist kleiner als "21-12-2026"). Das passiert deshalb im Service nach dem Laden in C#.
    /// </summary>
    private static readonly ValueConverter<DateOnly, string> DatumAlsText = new(
        datum => datum.ToString(Datumsformat, CultureInfo.InvariantCulture),
        text => DateOnly.ParseExact(text, Datumsformat, CultureInfo.InvariantCulture));

    /// <summary>
    /// ErstelltAm wird in UTC gespeichert. SQLite kennt keine Zeitzonen und liefert beim Lesen
    /// DateTimeKind.Unspecified; der Converter kennzeichnet den Wert wieder als UTC,
    /// damit er im JSON mit "Z" erscheint (z. B. 2026-12-07T13:30:00Z).
    /// Wird versehentlich eine Ortszeit (DateTime.Now) gesetzt, rechnet der Converter sie beim Speichern in UTC um.
    /// </summary>
    private static readonly ValueConverter<DateTime, DateTime> ZeitpunktAlsUtc = new(
        zeitpunkt => zeitpunkt.Kind == DateTimeKind.Local ? zeitpunkt.ToUniversalTime() : zeitpunkt,
        zeitpunkt => DateTime.SpecifyKind(zeitpunkt, DateTimeKind.Utc));

    /// <summary>Tabelle Abteilung.</summary>
    public DbSet<Abteilung> Abteilungen => Set<Abteilung>();

    /// <summary>Tabelle Mitarbeiter.</summary>
    public DbSet<Mitarbeiter> Mitarbeiter => Set<Mitarbeiter>();

    /// <summary>Tabelle Urlaubsantrag.</summary>
    public DbSet<Urlaubsantrag> Urlaubsantraege => Set<Urlaubsantrag>();

    /// <summary>
    /// Legt Tabellennamen, Spalten, Indizes und Beziehungen fest (Kapitel 6.2 und 6.3)
    /// und trägt die Testdaten aus SeedDaten ein.
    /// </summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // ---------- Abteilung ----------
        modelBuilder.Entity<Abteilung>(abteilung =>
        {
            // Tabellenname im Singular wie im Datenbankschema (Kapitel 6.2).
            abteilung.ToTable("Abteilung");

            abteilung.Property(a => a.Name).IsRequired().HasMaxLength(100);

            // R1: Abteilungsnamen sind eindeutig.
            abteilung.HasIndex(a => a.Name).IsUnique();

            // Testdaten: 3 Abteilungen (landen in der Migration, siehe SeedDaten).
            abteilung.HasData(SeedDaten.Abteilungen);
        });

        // ---------- Mitarbeiter ----------
        modelBuilder.Entity<Mitarbeiter>(mitarbeiter =>
        {
            mitarbeiter.ToTable("Mitarbeiter");

            mitarbeiter.Property(m => m.Vorname).IsRequired().HasMaxLength(50);
            mitarbeiter.Property(m => m.Nachname).IsRequired().HasMaxLength(50);
            mitarbeiter.Property(m => m.Email).IsRequired().HasMaxLength(100);
            mitarbeiter.Property(m => m.Position).HasMaxLength(100);
            mitarbeiter.Property(m => m.Eintrittsdatum).HasConversion(DatumAlsText);

            // R1: E-Mail-Adressen sind eindeutig.
            mitarbeiter.HasIndex(m => m.Email).IsUnique();

            // R2: Eine Abteilung mit Mitarbeitern darf nicht gelöscht werden (ON DELETE RESTRICT).
            mitarbeiter.HasOne(m => m.Abteilung)
                .WithMany(a => a.Mitarbeiter)
                .HasForeignKey(m => m.AbteilungId)
                .OnDelete(DeleteBehavior.Restrict);

            // Testdaten: 10 Mitarbeiter (landen in der Migration, siehe SeedDaten).
            mitarbeiter.HasData(SeedDaten.Mitarbeiter);
        });

        // ---------- Urlaubsantrag ----------
        modelBuilder.Entity<Urlaubsantrag>(antrag =>
        {
            antrag.ToTable("Urlaubsantrag");

            antrag.Property(u => u.Startdatum).HasConversion(DatumAlsText);
            antrag.Property(u => u.Enddatum).HasConversion(DatumAlsText);
            antrag.Property(u => u.Kommentar).HasMaxLength(250);
            antrag.Property(u => u.ErstelltAm).HasConversion(ZeitpunktAlsUtc);

            // Status als Zahl (0 = Beantragt, 1 = Genehmigt, 2 = Abgelehnt), Standardwert 0.
            // Zahlen sind der Standard von EF Core für Enums; HasConversion<int> macht es sichtbar.
            antrag.Property(u => u.Status)
                .HasConversion<int>()
                .HasDefaultValue(UrlaubsStatus.Beantragt);

            // R3: Wird ein Mitarbeiter gelöscht, werden seine Urlaubsanträge mitgelöscht (ON DELETE CASCADE).
            // Urlaubsantrag hat laut Klassendiagramm keine Navigation zum Mitarbeiter, deshalb HasOne<Mitarbeiter>().
            antrag.HasOne<Mitarbeiter>()
                .WithMany(m => m.Urlaubsantraege)
                .HasForeignKey(u => u.MitarbeiterId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
