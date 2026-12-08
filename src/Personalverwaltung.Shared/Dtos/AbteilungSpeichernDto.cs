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
    // Leerzeichen am Anfang und Ende werden schon beim Setzen entfernt, damit die
    // Längenprüfung (max. 100) den Namen so sieht, wie er gespeichert wird.
    // "field" ist das vom Compiler erzeugte Feld hinter der Eigenschaft (C# 14).
    public string Name
    {
        get;
        set => field = value?.Trim() ?? string.Empty;
    } = string.Empty;
}
