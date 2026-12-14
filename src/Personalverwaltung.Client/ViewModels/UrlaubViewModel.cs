using Personalverwaltung.Client.Services;

namespace Personalverwaltung.Client.ViewModels;

/// <summary>
/// ViewModel der Registerkarte „Urlaubsanträge“.
/// Vorerst nur ein Gerüst mit der Statuszeile. Liste, Statusfilter, Formular und Befehle
/// kommen mit Ticket #16 dazu (siehe Diagramm 06). Die View bindet schon jetzt an diese Namen;
/// solange es sie noch nicht gibt, bleiben die Buttons ohne Wirkung.
/// </summary>
public class UrlaubViewModel : StatusViewModelBase
{
    // Zugriff auf die API; kommt vom MainViewModel. Genutzt wird er ab Ticket #16.
    private readonly IApiClient _api;

    public UrlaubViewModel(IApiClient api)
    {
        _api = api;
    }
}
