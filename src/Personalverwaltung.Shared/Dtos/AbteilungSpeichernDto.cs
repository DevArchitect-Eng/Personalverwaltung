using System.ComponentModel.DataAnnotations;

namespace Personalverwaltung.Shared.Dtos;

/// <summary>
/// Eingaben zum Anlegen (POST) und Ändern (PUT) einer Abteilung.
/// Die Id steht beim Ändern in der URL, deshalb fehlt sie hier.
/// </summary>
public class AbteilungSpeichernDto
{
    [Required(ErrorMessage = "Der Name ist ein Pflichtfeld.")]
    [MaxLength(100, ErrorMessage = "Der Name darf höchstens 100 Zeichen lang sein.")]
    public string Name { get; set; } = string.Empty;
}
