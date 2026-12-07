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

    [Required(ErrorMessage = "Die E-Mail ist ein Pflichtfeld.")]
    [MaxLength(100, ErrorMessage = "Die E-Mail darf höchstens 100 Zeichen lang sein.")]
    [EmailAddress(ErrorMessage = "Die E-Mail hat kein gültiges Format.")]
    public string Email { get; set; } = string.Empty;

    [MaxLength(100, ErrorMessage = "Die Position darf höchstens 100 Zeichen lang sein.")]
    public string? Position { get; set; }

    // Nullable, damit [Required] ein fehlendes Datum erkennt.
    // Ein nicht-nullbares DateOnly hätte sonst still den Wert 01-01-0001.
    [Required(ErrorMessage = "Das Eintrittsdatum ist ein Pflichtfeld.")]
    public DateOnly? Eintrittsdatum { get; set; }

    // Ids beginnen in der Datenbank bei 1; 0 bedeutet "keine Abteilung ausgewählt".
    [Range(1, int.MaxValue, ErrorMessage = "Die Abteilung ist ein Pflichtfeld.")]
    public int AbteilungId { get; set; }
}
