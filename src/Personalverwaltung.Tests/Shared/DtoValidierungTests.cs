using System.ComponentModel.DataAnnotations;
using Personalverwaltung.Shared.Dtos;

namespace Personalverwaltung.Tests.Shared;

/// <summary>
/// Unit-Tests für die Validierungsattribute der DTOs: Pflichtfelder, Längen (Kapitel 6.2)
/// und deutsche Fehlermeldungen, die das Feld nennen (NF-01).
/// </summary>
public class DtoValidierungTests
{
    // Führt dieselbe Prüfung aus, die ASP.NET Core vor dem Controller macht,
    // und liefert die Fehlermeldungen zurück.
    private static List<string> Validiere(object dto)
    {
        var ergebnisse = new List<ValidationResult>();
        Validator.TryValidateObject(dto, new ValidationContext(dto), ergebnisse, validateAllProperties: true);
        return ergebnisse.Select(e => e.ErrorMessage ?? string.Empty).ToList();
    }

    private static MitarbeiterSpeichernDto GueltigerMitarbeiter() => new()
    {
        Vorname = "Anna",
        Nachname = "Schmidt",
        Email = "anna.schmidt@firma.de",
        Position = "Sachbearbeiterin",
        Eintrittsdatum = new DateOnly(2024, 3, 1),
        Urlaubstage = 30,
        AbteilungId = 1
    };

    [Fact]
    public void Mitarbeiter_Gueltig_HatKeineFehler()
    {
        Assert.Empty(Validiere(GueltigerMitarbeiter()));
    }

    [Fact]
    public void Mitarbeiter_OhnePflichtfelder_NenntJedesFeld()
    {
        var fehler = Validiere(new MitarbeiterSpeichernDto());

        Assert.Contains("Der Vorname ist ein Pflichtfeld.", fehler);
        Assert.Contains("Der Nachname ist ein Pflichtfeld.", fehler);
        Assert.Contains("Die E-Mail ist ein Pflichtfeld.", fehler);
        Assert.Contains("Das Eintrittsdatum ist ein Pflichtfeld.", fehler);
        Assert.Contains("Die Urlaubstage sind ein Pflichtfeld.", fehler);
        Assert.Contains("Die Abteilung ist ein Pflichtfeld.", fehler);
    }

    [Fact]
    public void Mitarbeiter_ZuLangeFelder_NenntMaximalLaenge()
    {
        var dto = GueltigerMitarbeiter();
        dto.Vorname = new string('a', 51);
        dto.Nachname = new string('a', 51);
        dto.Email = new string('a', 92) + "@firma.de"; // 101 Zeichen
        dto.Position = new string('a', 101);

        var fehler = Validiere(dto);

        Assert.Contains("Der Vorname darf höchstens 50 Zeichen lang sein.", fehler);
        Assert.Contains("Der Nachname darf höchstens 50 Zeichen lang sein.", fehler);
        Assert.Contains("Die E-Mail darf höchstens 100 Zeichen lang sein.", fehler);
        Assert.Contains("Die Position darf höchstens 100 Zeichen lang sein.", fehler);
    }

    [Fact]
    public void Mitarbeiter_MaximalLaengen_SindErlaubt()
    {
        var dto = GueltigerMitarbeiter();
        dto.Vorname = new string('a', 50);
        dto.Nachname = new string('a', 50);
        dto.Email = new string('a', 91) + "@firma.de"; // genau 100 Zeichen
        dto.Position = new string('a', 100);

        Assert.Empty(Validiere(dto));
    }

    [Fact]
    public void Mitarbeiter_UngueltigeEmail_NenntFeld()
    {
        var dto = GueltigerMitarbeiter();
        dto.Email = "keine-email";

        Assert.Contains("Die E-Mail hat kein gültiges Format.", Validiere(dto));
    }

    [Fact]
    public void Mitarbeiter_LeereEmail_NenntNurPflichtfeld()
    {
        var dto = GueltigerMitarbeiter();
        dto.Email = "";

        // Nur eine Meldung, nicht zusätzlich "kein gültiges Format".
        Assert.Equal(["Die E-Mail ist ein Pflichtfeld."], Validiere(dto));
    }

    [Fact]
    public void LeereOptionaleTexte_WerdenZuNull()
    {
        Assert.Null(new MitarbeiterSpeichernDto { Position = "  " }.Position);
        Assert.Null(new UrlaubsantragErstellenDto { Kommentar = "" }.Kommentar);
        Assert.Null(new UrlaubsantragAendernDto { Kommentar = " " }.Kommentar);
        Assert.Equal("Teamleitung", new MitarbeiterSpeichernDto { Position = "Teamleitung" }.Position);
    }

    [Fact]
    public void Abteilung_NameFehltOderZuLang_NenntFeld()
    {
        Assert.Contains("Der Name ist ein Pflichtfeld.", Validiere(new AbteilungSpeichernDto { Name = "" }));
        Assert.Contains("Der Name darf höchstens 100 Zeichen lang sein.",
            Validiere(new AbteilungSpeichernDto { Name = new string('a', 101) }));
        Assert.Empty(Validiere(new AbteilungSpeichernDto { Name = new string('a', 100) }));
    }

    [Fact]
    public void UrlaubsantragErstellen_OhnePflichtfelder_NenntJedesFeld()
    {
        var fehler = Validiere(new UrlaubsantragErstellenDto());

        Assert.Contains("Der Mitarbeiter ist ein Pflichtfeld.", fehler);
        Assert.Contains("Das Startdatum ist ein Pflichtfeld.", fehler);
        Assert.Contains("Das Enddatum ist ein Pflichtfeld.", fehler);
    }

    [Fact]
    public void UrlaubsantragErstellen_KommentarZuLang_NenntFeld()
    {
        var dto = new UrlaubsantragErstellenDto
        {
            MitarbeiterId = 1,
            Startdatum = new DateOnly(2026, 12, 21),
            Enddatum = new DateOnly(2026, 12, 23),
            Kommentar = new string('a', 251)
        };

        Assert.Contains("Der Kommentar darf höchstens 250 Zeichen lang sein.", Validiere(dto));

        dto.Kommentar = new string('a', 250);
        Assert.Empty(Validiere(dto));
    }

    [Fact]
    public void UrlaubsantragAendern_OhnePflichtfelder_NenntJedesFeld()
    {
        var fehler = Validiere(new UrlaubsantragAendernDto { Kommentar = new string('a', 251) });

        Assert.Contains("Das Startdatum ist ein Pflichtfeld.", fehler);
        Assert.Contains("Das Enddatum ist ein Pflichtfeld.", fehler);
        Assert.Contains("Der Kommentar darf höchstens 250 Zeichen lang sein.", fehler);
    }
}
