using System.ComponentModel.DataAnnotations;

namespace Personalverwaltung.Shared.Dtos;

/// <summary>
/// Eingaben zum Erfassen eines Urlaubsantrags (POST /api/urlaubsantraege).
/// Status und ErstelltAm setzt die API selbst.
/// </summary>
/// <remarks>
/// Ob das Enddatum vor dem Startdatum liegt, prüft der Service (Regel R4),
/// nicht ein Attribut, weil dafür zwei Felder verglichen werden müssen.
/// </remarks>
public class UrlaubsantragErstellenDto
{
    // Ids beginnen in der Datenbank bei 1; 0 bedeutet "kein Mitarbeiter ausgewählt".
    [Range(1, int.MaxValue, ErrorMessage = "Der Mitarbeiter ist ein Pflichtfeld.")]
    public int MitarbeiterId { get; set; }

    // Nullable, damit [Required] ein fehlendes Datum erkennt (siehe MitarbeiterSpeichernDto).
    [Required(ErrorMessage = "Das Startdatum ist ein Pflichtfeld.")]
    public DateOnly? Startdatum { get; set; }

    [Required(ErrorMessage = "Das Enddatum ist ein Pflichtfeld.")]
    public DateOnly? Enddatum { get; set; }

    // Ein leerer Text (z. B. geleertes Textfeld im Client) wird zu null,
    // damit in der Datenbank einheitlich NULL steht statt mal NULL und mal "".
    [MaxLength(250, ErrorMessage = "Der Kommentar darf höchstens 250 Zeichen lang sein.")]
    public string? Kommentar
    {
        get;
        set => field = string.IsNullOrWhiteSpace(value) ? null : value;
    }
}
