using Personalverwaltung.Api.Models;

namespace Personalverwaltung.Api.Data;

/// <summary>
/// Testdaten (Seed) für die Datenbank: 3 Abteilungen und 10 Mitarbeiter (TS-01, Sprint Backlog 1).
/// Sie werden in PersonalDbContext.OnModelCreating mit HasData eingetragen und landen dadurch
/// in der Migration. Beim ersten Start der API stehen sie also sofort in personal.db.
/// </summary>
/// <remarks>
/// Regeln für Seed-Daten in EF Core:
/// - Die Ids müssen fest vorgegeben sein, weil EF Core sie in die Migration schreibt.
/// - Alle Werte müssen fest sein (kein DateTime.Now o. Ä.), sonst sieht EF Core bei jedem Start
///   ein geändertes Modell und verlangt eine neue Migration.
/// - Navigationseigenschaften (z. B. Mitarbeiter.Abteilung) bleiben leer; verknüpft wird über die Id.
/// Werden die Daten hier geändert, muss eine neue Migration erzeugt werden.
/// </remarks>
public static class SeedDaten
{
    /// <summary>Die drei Abteilungen. Alle haben Mitarbeiter (leere Abteilungen legt man zum Testen selbst an).</summary>
    public static Abteilung[] Abteilungen =>
    [
        new() { Id = 1, Name = "Vertrieb" },
        new() { Id = 2, Name = "Personal" },
        new() { Id = 3, Name = "IT" }
    ];

    /// <summary>
    /// Urlaubstage, die jeder Seed-Mitarbeiter bekommt (R7). Denselben Startwert bekommen bei der
    /// Migration AddUrlaubstage auch Mitarbeiter, die schon vorher in der Datenbank standen.
    /// </summary>
    public const int StartUrlaubstage = 30;

    /// <summary>
    /// Zehn Mitarbeiter, verteilt auf alle drei Abteilungen (4 / 3 / 3), mit eindeutigen E-Mails.
    /// "Müller" ist dabei, damit die Suche „mül“ (TF-10) auch manuell nachvollziehbar ist.
    /// </summary>
    public static Mitarbeiter[] Mitarbeiter =>
    [
        // Vertrieb (Abteilung 1)
        new() { Id = 1, Vorname = "Anna", Nachname = "Schmidt", Email = "anna.schmidt@firma.de", Position = "Vertriebsleiterin", Eintrittsdatum = new DateOnly(2018, 4, 1), Urlaubstage = StartUrlaubstage, AbteilungId = 1 },
        new() { Id = 2, Vorname = "Thomas", Nachname = "Müller", Email = "thomas.mueller@firma.de", Position = "Außendienst", Eintrittsdatum = new DateOnly(2020, 9, 15), Urlaubstage = StartUrlaubstage, AbteilungId = 1 },
        new() { Id = 3, Vorname = "Laura", Nachname = "Becker", Email = "laura.becker@firma.de", Position = "Innendienst", Eintrittsdatum = new DateOnly(2022, 1, 10), Urlaubstage = StartUrlaubstage, AbteilungId = 1 },
        new() { Id = 4, Vorname = "Jonas", Nachname = "Wagner", Email = "jonas.wagner@firma.de", Position = null, Eintrittsdatum = new DateOnly(2025, 8, 1), Urlaubstage = StartUrlaubstage, AbteilungId = 1 },

        // Personal (Abteilung 2)
        new() { Id = 5, Vorname = "Sabine", Nachname = "Fischer", Email = "sabine.fischer@firma.de", Position = "Personalleiterin", Eintrittsdatum = new DateOnly(2015, 3, 1), Urlaubstage = StartUrlaubstage, AbteilungId = 2 },
        new() { Id = 6, Vorname = "Michael", Nachname = "Weber", Email = "michael.weber@firma.de", Position = "Sachbearbeiter", Eintrittsdatum = new DateOnly(2019, 6, 1), Urlaubstage = StartUrlaubstage, AbteilungId = 2 },
        new() { Id = 7, Vorname = "Julia", Nachname = "Hoffmann", Email = "julia.hoffmann@firma.de", Position = "Sachbearbeiterin", Eintrittsdatum = new DateOnly(2023, 2, 15), Urlaubstage = StartUrlaubstage, AbteilungId = 2 },

        // IT (Abteilung 3)
        new() { Id = 8, Vorname = "Daniel", Nachname = "Schulz", Email = "daniel.schulz@firma.de", Position = "IT-Leiter", Eintrittsdatum = new DateOnly(2017, 10, 1), Urlaubstage = StartUrlaubstage, AbteilungId = 3 },
        new() { Id = 9, Vorname = "Lena", Nachname = "Koch", Email = "lena.koch@firma.de", Position = "Softwareentwicklerin", Eintrittsdatum = new DateOnly(2021, 5, 3), Urlaubstage = StartUrlaubstage, AbteilungId = 3 },
        new() { Id = 10, Vorname = "Felix", Nachname = "Richter", Email = "felix.richter@firma.de", Position = "Systemadministrator", Eintrittsdatum = new DateOnly(2024, 11, 4), Urlaubstage = StartUrlaubstage, AbteilungId = 3 }
    ];
}
