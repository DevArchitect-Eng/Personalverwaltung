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
    }

    /// <summary>ViewModel der Registerkarte „Mitarbeiter“.</summary>
    public MitarbeiterViewModel MitarbeiterVM { get; }

    /// <summary>ViewModel der Registerkarte „Abteilungen“.</summary>
    public AbteilungenViewModel AbteilungenVM { get; }

    /// <summary>ViewModel der Registerkarte „Urlaubsanträge“.</summary>
    public UrlaubViewModel UrlaubVM { get; }
}
