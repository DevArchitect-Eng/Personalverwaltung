using Personalverwaltung.Api.Models;
using Personalverwaltung.Shared.Enums;

namespace Personalverwaltung.Tests.Models;

/// <summary>
/// Unit-Tests für die Entität Urlaubsantrag: Standardwerte und BerechneWerktage().
/// Der Testfall TF-14 selbst (über den Service) steht in Services/UrlaubsantragServiceTests.
/// </summary>
public class UrlaubsantragTests
{
    // Kleiner Helfer, damit die Tests nur den Zeitraum nennen müssen.
    private static int Werktage(DateOnly start, DateOnly ende) =>
        new Urlaubsantrag { Startdatum = start, Enddatum = ende }.BerechneWerktage();

    [Fact]
    public void BerechneWerktage_GanzeWocheMoBisSo_Liefert5()
    {
        // 07.12.2026 ist ein Montag, 13.12.2026 ein Sonntag (Grundlage für TF-14).
        Assert.Equal(5, Werktage(new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 13)));
    }

    [Fact]
    public void BerechneWerktage_StartGleichEnde_ZaehltDenTagMit()
    {
        // Ein einzelner Mittwoch ist ein Werktag, ein einzelner Samstag nicht.
        Assert.Equal(1, Werktage(new DateOnly(2026, 12, 9), new DateOnly(2026, 12, 9)));
        Assert.Equal(0, Werktage(new DateOnly(2026, 12, 12), new DateOnly(2026, 12, 12)));
    }

    [Fact]
    public void BerechneWerktage_UeberJahreswechsel_ZaehltNurMoBisFr()
    {
        // Mo 28.12.2026 bis Fr 08.01.2027: zwei volle Arbeitswochen, Feiertage zählen nicht extra.
        Assert.Equal(10, Werktage(new DateOnly(2026, 12, 28), new DateOnly(2027, 1, 8)));
    }

    [Fact]
    public void BerechneWerktage_BisZumLetztenMoeglichenDatum_WirftKeinenFehler()
    {
        // 27.12.9999 ist ein Montag, 31.12.9999 (DateOnly.MaxValue) ein Freitag.
        Assert.Equal(5, Werktage(new DateOnly(9999, 12, 27), DateOnly.MaxValue));
    }

    [Fact]
    public void BerechneWerktage_EndeVorStart_Liefert0()
    {
        Assert.Equal(0, Werktage(new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 7)));
    }

    [Fact]
    public void NeuerAntrag_HatStatusBeantragtUndUtcZeitpunkt()
    {
        var antrag = new Urlaubsantrag();

        Assert.Equal(UrlaubsStatus.Beantragt, antrag.Status);
        Assert.Equal(DateTimeKind.Utc, antrag.ErstelltAm.Kind);
    }
}
