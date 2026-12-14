using System.Collections.ObjectModel;
using Personalverwaltung.Client.Services;
using Personalverwaltung.Shared.Dtos;

namespace Personalverwaltung.Client.ViewModels;

/// <summary>
/// ViewModel der Registerkarte „Mitarbeiter“.
/// Vorerst nur ein Gerüst mit der Statuszeile und der Abteilungsliste. Mitarbeiterliste, Filter,
/// Formular und Befehle kommen mit Ticket #13 dazu (siehe Diagramm 06). Die View bindet schon jetzt an diese Namen;
/// solange es sie noch nicht gibt, bleiben die Buttons ohne Wirkung.
/// </summary>
public class MitarbeiterViewModel : ViewModelBase
{
    // Zugriff auf die API; kommt vom MainViewModel.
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

    /// <summary>
    /// Alle Abteilungen für die Auswahllisten der Registerkarte (Filter und Formular, Ticket #13).
    /// </summary>
    public ObservableCollection<AbteilungDto> Abteilungen { get; } = new();

    /// <summary>
    /// Lädt die Abteilungen von der API. Wird beim Programmstart vom MainViewModel aufgerufen und
    /// erneut, sobald in der Registerkarte „Abteilungen“ etwas gespeichert oder gelöscht wurde (US-05).
    /// </summary>
    public async Task AbteilungenLadenAsync()
    {
        try
        {
            var abteilungen = await _api.GetAbteilungenAsync();

            Abteilungen.Clear();
            foreach (var abteilung in abteilungen)
            {
                Abteilungen.Add(abteilung);
            }
        }
        catch (ApiException ex)
        {
            // Z. B. API nicht gestartet: Meldung anzeigen statt abstürzen.
            Statusmeldung = ex.Message;
        }
    }
}
