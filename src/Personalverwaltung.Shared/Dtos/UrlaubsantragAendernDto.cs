using System.ComponentModel.DataAnnotations;

namespace Personalverwaltung.Shared.Dtos;

/// <summary>
/// Eingaben zum Ändern eines Urlaubsantrags (PUT /api/urlaubsantraege/{id}).
/// Ohne MitarbeiterId: Der Mitarbeiter steht nach dem Erfassen fest.
/// </summary>
public class UrlaubsantragAendernDto
{
    [Required(ErrorMessage = "Das Startdatum ist ein Pflichtfeld.")]
    public DateOnly? Startdatum { get; set; }

    [Required(ErrorMessage = "Das Enddatum ist ein Pflichtfeld.")]
    public DateOnly? Enddatum { get; set; }

    [MaxLength(250, ErrorMessage = "Der Kommentar darf höchstens 250 Zeichen lang sein.")]
    public string? Kommentar { get; set; }
}
