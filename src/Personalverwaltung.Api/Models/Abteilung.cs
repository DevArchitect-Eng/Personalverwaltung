namespace Personalverwaltung.Api.Models;

/// <summary>
/// Abteilung des Unternehmens, z. B. „Vertrieb“ (Tabelle Abteilung, Kapitel 6.2).
/// Längen, Eindeutigkeit und Löschverhalten stehen in PersonalDbContext.OnModelCreating.
/// </summary>
public class Abteilung
{
    /// <summary>Primärschlüssel, wird von der Datenbank vergeben.</summary>
    public int Id { get; set; }

    /// <summary>Name der Abteilung, Pflicht, eindeutig, max. 100 Zeichen (Regel R1).</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Navigationseigenschaft: alle Mitarbeiter dieser Abteilung (1:n).</summary>
    public List<Mitarbeiter> Mitarbeiter { get; set; } = [];
}
