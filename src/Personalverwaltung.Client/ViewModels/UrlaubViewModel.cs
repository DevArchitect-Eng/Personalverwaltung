namespace Personalverwaltung.Client.ViewModels;

/// <summary>
/// ViewModel der Registerkarte „Urlaubsanträge“.
/// Vorerst nur ein Gerüst mit der Statuszeile. Liste, Statusfilter, Formular und Befehle
/// kommen mit Ticket #16 dazu (siehe Diagramm 06). Die View bindet schon jetzt an diese Namen;
/// solange es sie noch nicht gibt, bleiben die Buttons ohne Wirkung.
/// </summary>
public class UrlaubViewModel : ViewModelBase
{
    private string _statusmeldung = string.Empty;

    /// <summary>
    /// Text der Statuszeile unten in der Registerkarte, z. B. eine Erfolgs- oder Fehlermeldung.
    /// </summary>
    public string Statusmeldung
    {
        get => _statusmeldung;
        set => SetProperty(ref _statusmeldung, value);
    }
}
