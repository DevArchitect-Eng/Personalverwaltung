using System.Text.Json;
using Personalverwaltung.Shared.Enums;

namespace Personalverwaltung.Tests.Shared;

/// <summary>
/// Unit-Tests für das Enum UrlaubsStatus aus Shared.
/// </summary>
public class UrlaubsStatusTests
{
    [Fact]
    public void Werte_EntsprechenDerDatenbank()
    {
        // Die Zahlen werden in der Datenbank gespeichert (Kapitel 6.2) und dürfen sich nicht ändern.
        Assert.Equal(0, (int)UrlaubsStatus.Beantragt);
        Assert.Equal(1, (int)UrlaubsStatus.Genehmigt);
        Assert.Equal(2, (int)UrlaubsStatus.Abgelehnt);
        Assert.Equal(3, Enum.GetValues<UrlaubsStatus>().Length);
    }

    [Fact]
    public void Json_EnthaeltStatusAlsText()
    {
        // Kein eigener Converter nötig: Das Attribut am Enum sorgt für die Textdarstellung.
        var json = JsonSerializer.Serialize(UrlaubsStatus.Genehmigt);

        Assert.Equal("\"Genehmigt\"", json);
        Assert.Equal(UrlaubsStatus.Abgelehnt, JsonSerializer.Deserialize<UrlaubsStatus>("\"Abgelehnt\""));
    }

    [Theory]
    [InlineData("1")]            // gültige Zahl, aber Zahlen sind nicht erlaubt
    [InlineData("7")]            // Status, den es nicht gibt
    [InlineData("\"Storniert\"")] // unbekannter Text
    public void Json_ZahlOderUnbekannterText_WirftJsonException(string json)
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<UrlaubsStatus>(json));
    }
}
