using Personalverwaltung.Client.Services;

namespace Personalverwaltung.Client.ViewModels;

/// <summary>
/// ViewModel der Registerkarte „Mitarbeiter“.
/// Vorerst nur ein Gerüst mit der Statuszeile. Liste, Filter, Formular und Befehle
/// kommen mit Ticket #13 dazu (siehe Diagramm 06). Die View bindet schon jetzt an diese Namen;
/// solange es sie noch nicht gibt, bleiben die Buttons ohne Wirkung.
/// </summary>
public class MitarbeiterViewModel : ViewModelBase
{
    // Zugriff auf die API; kommt vom MainViewModel. Genutzt wird er ab Ticket #13.
    private readonly IApiClient _api;

    private string _statusmeldung = string.Empty;

    public MitarbeiterViewModel(IApiClient api)
    {
        _api = api;
    }

    /// <summary>
    /// Text der Statuszeile unten in der Registerkarte, z. B. eine Erfolgs- oder Fehlermeldung.
    /// </summary>
    public string Statusmeldung
    {
        get => _statusmeldung;
        set => SetProperty(ref _statusmeldung, value);
    }
}
