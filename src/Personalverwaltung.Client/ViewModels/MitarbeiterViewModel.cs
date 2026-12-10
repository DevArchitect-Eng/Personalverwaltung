namespace Personalverwaltung.Client.ViewModels;

/// <summary>
/// ViewModel der Registerkarte „Mitarbeiter“.
/// Vorerst nur ein Gerüst mit der Statuszeile. Liste, Filter, Formular und Befehle
/// kommen mit Ticket #13 dazu (siehe Diagramm 06). Die View bindet schon jetzt an diese Namen;
/// solange es sie noch nicht gibt, bleiben die Buttons ohne Wirkung.
/// </summary>
public class MitarbeiterViewModel : ViewModelBase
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
