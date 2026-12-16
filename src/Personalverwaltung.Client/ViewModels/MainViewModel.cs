using Personalverwaltung.Client.Services;

namespace Personalverwaltung.Client.ViewModels;

/// <summary>
/// ViewModel des Hauptfensters. Es enthält für jede Registerkarte ein eigenes ViewModel;
/// das Hauptfenster gibt sie per Data Binding an die jeweilige View weiter
/// (z. B. <c>DataContext="{Binding MitarbeiterVM}"</c>).
/// Erzeugt wird es in App.xaml.cs und dort als DataContext des Hauptfensters gesetzt.
/// </summary>
public class MainViewModel : ViewModelBase
{
    /// <param name="api">Der eine ApiClient aus App.xaml.cs; alle drei ViewModels teilen ihn sich.</param>
    public MainViewModel(IApiClient api)
    {
        // Die drei ViewModels entstehen einmal beim Start und leben so lange wie das Fenster.
        // Deshalb reichen Eigenschaften ohne Setter, eine Änderungsmeldung ist nicht nötig.
        MitarbeiterVM = new MitarbeiterViewModel(api);
        AbteilungenVM = new AbteilungenViewModel(api);
        UrlaubVM = new UrlaubViewModel(api);

        // Ändert sich eine Abteilung, lädt die Mitarbeiter-Registerkarte ihre Abteilungen neu,
        // damit z. B. eine neue Abteilung ohne Neustart in der Auswahlliste steht (US-05).
        // Die beiden ViewModels kennen sich nicht; nur das MainViewModel verbindet sie.
        AbteilungenVM.AbteilungenGeaendert += async (_, _) => await MitarbeiterVM.AbteilungenLadenAsync();

        // Umgekehrt ändert ein neuer oder gelöschter Mitarbeiter die Anzahl Mitarbeiter je Abteilung.
        // Die Abteilungsliste wird deshalb neu geladen; die dort ausgewählte Abteilung bleibt ausgewählt.
        MitarbeiterVM.MitarbeiterGeaendert += async (_, _) =>
            await AbteilungenVM.LadenAsync(AbteilungenVM.Ausgewaehlt?.Id);

        // Ein genehmigter oder gelöschter Urlaubsantrag ändert den Resturlaub eines Mitarbeiters (R7).
        // Die Mitarbeiterliste wird deshalb neu geladen; Auswahl und Formular bleiben dabei erhalten.
        UrlaubVM.UrlaubGeaendert += async (_, _) => await MitarbeiterVM.ListeNeuLadenAsync();

        // Daten beim Start laden. Ein Konstruktor kann nicht auf das Ergebnis warten (kein await);
        // mit "_ =" wird der Aufruf bewusst nur gestartet. Fehler fangen die Methoden selbst ab
        // und zeigen sie in der Statuszeile, deshalb geht hier nichts verloren.
        _ = AbteilungenVM.LadenAsync();
        // Lädt die Abteilungen für die Auswahllisten und danach die Mitarbeiterliste (US-01).
        _ = MitarbeiterVM.AbteilungenLadenAsync();
    }

    /// <summary>ViewModel der Registerkarte „Mitarbeiter“.</summary>
    public MitarbeiterViewModel MitarbeiterVM { get; }

    /// <summary>ViewModel der Registerkarte „Abteilungen“.</summary>
    public AbteilungenViewModel AbteilungenVM { get; }

    /// <summary>ViewModel der Registerkarte „Urlaubsanträge“.</summary>
    public UrlaubViewModel UrlaubVM { get; }
}
