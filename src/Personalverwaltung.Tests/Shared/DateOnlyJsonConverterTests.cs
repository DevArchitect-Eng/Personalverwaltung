using System.Text.Json;
using Personalverwaltung.Shared.Json;

namespace Personalverwaltung.Tests.Shared;

/// <summary>
/// Unit-Tests für den DateOnlyJsonConverter aus Shared (Format dd-MM-yyyy).
/// </summary>
public class DateOnlyJsonConverterTests
{
    // Dieselben Einstellungen, die API und Client später registrieren.
    private static readonly JsonSerializerOptions Optionen = new()
    {
        Converters = { new DateOnlyJsonConverter() }
    };

    [Fact]
    public void Schreiben_LiefertFormatTagMonatJahr()
    {
        var json = JsonSerializer.Serialize(new DateOnly(2026, 12, 21), Optionen);

        Assert.Equal("\"21-12-2026\"", json);
    }

    [Fact]
    public void Lesen_ErkenntFormatTagMonatJahr()
    {
        var datum = JsonSerializer.Deserialize<DateOnly>("\"21-12-2026\"", Optionen);

        Assert.Equal(new DateOnly(2026, 12, 21), datum);
    }

    [Theory]
    [InlineData("\"2026-12-21\"")]   // ISO-Format statt dd-MM-yyyy
    [InlineData("\"12-21-2026\"")]   // Monat und Tag vertauscht
    [InlineData("\"31-02-2026\"")]   // Datum existiert nicht
    [InlineData("\"21.12.2026\"")]   // falsches Trennzeichen
    [InlineData("\"\"")]             // leerer Text
    [InlineData("20261221")]         // Zahl statt Text
    [InlineData("{}")]               // Objekt statt Text
    public void Lesen_FalschesFormat_WirftJsonException(string json)
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<DateOnly>(json, Optionen));
    }
}
