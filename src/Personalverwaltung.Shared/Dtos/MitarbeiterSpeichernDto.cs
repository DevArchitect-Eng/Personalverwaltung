using System.ComponentModel.DataAnnotations;

namespace Personalverwaltung.Shared.Dtos;

/// <summary>
/// Eingaben zum Anlegen (POST) und Ändern (PUT) eines Mitarbeiters.
/// Ohne Id (steht beim Ändern in der URL) und ohne AbteilungName (ergibt sich aus der AbteilungId).
/// </summary>
public class MitarbeiterSpeichernDto
{
    [Required(ErrorMessage = "Der Vorname ist ein Pflichtfeld.")]
    [MaxLength(50, ErrorMessage = "Der Vorname darf höchstens 50 Zeichen lang sein.")]
    public string Vorname { get; set; } = string.Empty;

    [Required(ErrorMessage = "Der Nachname ist ein Pflichtfeld.")]
    [MaxLength(50, ErrorMessage = "Der Nachname darf höchstens 50 Zeichen lang sein.")]
    public string Nachname { get; set; } = string.Empty;

    // RegularExpression statt [EmailAddress]: Ein leerer Text gilt hier als gültig, sodass bei
    // fehlender E-Mail nur die Pflichtfeld-Meldung erscheint und nicht zusätzlich "kein gültiges Format".
    // Muster: Text ohne Leerzeichen, genau ein @, danach eine Domain mit Punkt.
    [Required(ErrorMessage = "Die E-Mail ist ein Pflichtfeld.")]
    [MaxLength(100, ErrorMessage = "Die E-Mail darf höchstens 100 Zeichen lang sein.")]
    [RegularExpression(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", ErrorMessage = "Die E-Mail hat kein gültiges Format.")]
    public string Email { get; set; } = string.Empty;

    // Ein leerer Text (z. B. geleertes Textfeld im Client) wird zu null,
    // damit in der Datenbank einheitlich NULL steht statt mal NULL und mal "".
    [MaxLength(100, ErrorMessage = "Die Position darf höchstens 100 Zeichen lang sein.")]
    public string? Position
    {
        get;
        set => field = string.IsNullOrWhiteSpace(value) ? null : value;
    }

    // Nullable, damit [Required] ein fehlendes Datum erkennt.
    // Ein nicht-nullbares DateOnly hätte sonst still den Wert 01-01-0001.
    [Required(ErrorMessage = "Das Eintrittsdatum ist ein Pflichtfeld.")]
    public DateOnly? Eintrittsdatum { get; set; }

    // Nullable aus demselben Grund wie beim Eintrittsdatum: Fehlt der Wert im JSON, meldet
    // [Required] das Pflichtfeld, statt still 0 Urlaubstage zu speichern (R7).
    [Required(ErrorMessage = "Die Urlaubstage sind ein Pflichtfeld.")]
    [Range(0, 100, ErrorMessage = "Die Urlaubstage müssen zwischen 0 und 100 liegen.")]
    public int? Urlaubstage { get; set; }

    // Ids beginnen in der Datenbank bei 1; 0 bedeutet "keine Abteilung ausgewählt".
    [Range(1, int.MaxValue, ErrorMessage = "Die Abteilung ist ein Pflichtfeld.")]
    public int AbteilungId { get; set; }
}
