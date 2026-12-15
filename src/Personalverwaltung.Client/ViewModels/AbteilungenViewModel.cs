using System.Collections.ObjectModel;
using System.Windows.Input;
using Personalverwaltung.Client.Commands;
using Personalverwaltung.Client.Services;
using Personalverwaltung.Shared.Dtos;

namespace Personalverwaltung.Client.ViewModels;

/// <summary>
/// ViewModel der Registerkarte „Abteilungen“ (US-05, Kapitel 9, Diagramm 06).
/// Links die Liste mit Name und Anzahl Mitarbeiter, rechts das Formular mit dem Feld Name,
/// unten die Buttons Neu, Speichern, Abbrechen und Löschen sowie die Statuszeile.
/// </summary>
/// <remarks>
/// Das Formular arbeitet nicht direkt auf dem Datensatz in der Liste, sondern auf einer Kopie
/// (der Eigenschaft <see cref="Name"/>). So verändert eine Eingabe die Liste erst nach dem
/// Speichern, und Abbrechen kann den gespeicherten Stand einfach wieder ins Formular holen.
/// </remarks>
public class AbteilungenViewModel : StatusViewModelBase
{
    // Zugriff auf die API; kommt vom MainViewModel.
    private readonly IApiClient _api;

    private AbteilungDto? _ausgewaehlt;
    private string _name = string.Empty;

    // true, solange ein Aufruf an die API läuft. Dann sind alle Buttons deaktiviert,
    // damit z. B. ein Doppelklick auf Speichern die Abteilung nicht zweimal anlegt.
    private bool _arbeitet;

    public AbteilungenViewModel(IApiClient api)
    {
        _api = api;

        // Die Befehle rufen async-Methoden auf (siehe RelayCommand). Die zweite Lambda-Funktion
        // entscheidet jeweils, ob der Button gerade aktiv ist.
        NeuCommand = new RelayCommand(_ => Neu(), _ => !_arbeitet);
        SpeichernCommand = new RelayCommand(async _ => await SpeichernAsync(),
            _ => !_arbeitet && !string.IsNullOrWhiteSpace(Name));
        AbbrechenCommand = new RelayCommand(_ => Abbrechen(), _ => !_arbeitet);
        // Löschen nur bei einer ausgewählten Abteilung ohne Mitarbeiter (US-05).
        // Der Tooltip am Button erklärt, warum er sonst deaktiviert ist.
        LoeschenCommand = new RelayCommand(async _ => await LoeschenAsync(),
            _ => !_arbeitet && Ausgewaehlt is { AnzahlMitarbeiter: 0 });
    }

    /// <summary>
    /// Wird ausgelöst, nachdem eine Abteilung angelegt, umbenannt oder gelöscht wurde.
    /// Das MainViewModel hängt sich daran und lässt die Mitarbeiter-Registerkarte ihre
    /// Abteilungs-Auswahllisten neu laden (US-05: neue Abteilungen stehen sofort zur Verfügung).
    /// </summary>
    public event EventHandler? AbteilungenGeaendert;

    /// <summary>Die Liste links, sortiert nach Name (sortiert liefert sie schon die API).</summary>
    public ObservableCollection<AbteilungDto> Abteilungen { get; } = new();

    /// <summary>
    /// Die in der Liste ausgewählte Abteilung oder <c>null</c> (keine Auswahl bzw. „Neu“).
    /// Eine neue Auswahl füllt das Formular mit ihrem Namen.
    /// </summary>
    public AbteilungDto? Ausgewaehlt
    {
        get => _ausgewaehlt;
        set
        {
            if (SetProperty(ref _ausgewaehlt, value))
            {
                Name = value?.Name ?? string.Empty;
            }
        }
    }

    /// <summary>Das Feld „Name“ im Formular (die Kopie, siehe Klassenbeschreibung).</summary>
    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    /// <summary>Leert das Formular für eine neue Abteilung.</summary>
    public ICommand NeuCommand { get; }

    /// <summary>Legt die Abteilung an (POST) oder benennt die ausgewählte um (PUT).</summary>
    public ICommand SpeichernCommand { get; }

    /// <summary>Verwirft die Eingabe und zeigt wieder den gespeicherten Namen.</summary>
    public ICommand AbbrechenCommand { get; }

    /// <summary>Löscht die ausgewählte Abteilung (nur ohne Mitarbeiter).</summary>
    public ICommand LoeschenCommand { get; }

    /// <summary>
    /// Lädt die Liste von der API. Wird beim Programmstart vom MainViewModel aufgerufen
    /// und nach jedem Speichern und Löschen.
    /// </summary>
    /// <param name="auswaehlenId">Id der Abteilung, die danach ausgewählt sein soll, sonst keine Auswahl.</param>
    /// <returns>true, wenn die Liste geladen wurde; false bei einem Fehler (steht dann in der Statuszeile).</returns>
    public async Task<bool> LadenAsync(int? auswaehlenId = null)
    {
        try
        {
            var abteilungen = await _api.GetAbteilungenAsync();

            Abteilungen.Clear();
            foreach (var abteilung in abteilungen)
            {
                Abteilungen.Add(abteilung);
            }

            // Nach dem Neuladen sind es neue Objekte; die Auswahl wird deshalb über die Id gesucht.
            Ausgewaehlt = Abteilungen.FirstOrDefault(a => a.Id == auswaehlenId);
            return true;
        }
        catch (ApiException ex)
        {
            // Z. B. API nicht gestartet (TF-17): Meldung anzeigen statt abstürzen.
            ZeigeFehler(ex.Message);
            return false;
        }
    }

    private void Neu()
    {
        // Ohne Auswahl legt Speichern eine neue Abteilung an; das Formular wird dabei geleert.
        Ausgewaehlt = null;
        Name = string.Empty;
        Statusmeldung = "Neue Abteilung: Namen eingeben und speichern.";
    }

    private void Abbrechen()
    {
        // Gespeicherten Stand wiederherstellen; bei „Neu“ ist das ein leeres Feld.
        Name = Ausgewaehlt?.Name ?? string.Empty;
        Statusmeldung = "Änderungen verworfen.";
    }

    private async Task SpeichernAsync()
    {
        // Die Eingaben als DTO; Leerzeichen am Anfang und Ende entfernt das DTO selbst.
        var dto = new AbteilungSpeichernDto { Name = Name };

        await AusfuehrenAsync(async () =>
        {
            int id;
            if (Ausgewaehlt is null)
            {
                // Keine Auswahl: neue Abteilung anlegen. Die API gibt sie mit der neuen Id zurück.
                var neu = await _api.CreateAbteilungAsync(dto);
                id = neu.Id;
            }
            else
            {
                // Vorhandene Abteilung umbenennen.
                id = Ausgewaehlt.Id;
                await _api.UpdateAbteilungAsync(id, dto);
            }

            // Liste neu laden, damit Name und Sortierung stimmen, und den Datensatz wieder auswählen.
            if (await LadenAsync(id))
            {
                Statusmeldung = $"Abteilung „{dto.Name}“ wurde gespeichert.";
            }
            AbteilungenGeaendert?.Invoke(this, EventArgs.Empty);
        });
    }

    private async Task LoeschenAsync()
    {
        if (Ausgewaehlt is null)
        {
            return;
        }

        var abteilung = Ausgewaehlt;

        // Sicherheitsabfrage (TF-18): Bei „Nein“ passiert nichts, auch kein Aufruf der API.
        if (!LoeschenBestaetigen($"die Abteilung „{abteilung.Name}“"))
        {
            return;
        }

        await AusfuehrenAsync(async () =>
        {
            try
            {
                await _api.DeleteAbteilungAsync(abteilung.Id);
            }
            catch (ApiException ex) when (ex.StatusCode == 409)
            {
                // Die Abteilung hat inzwischen doch Mitarbeiter (die Anzahl in der Liste war veraltet).
                // Hinweis der API anzeigen und die Liste neu laden: Danach stimmt die Anzahl,
                // und der Löschen-Button ist deaktiviert. LadenAsync überschreibt die Meldung nicht.
                ZeigeFehler(ex.Message);
                await LadenAsync(abteilung.Id);
                return;
            }

            if (await LadenAsync())
            {
                Statusmeldung = $"Abteilung „{abteilung.Name}“ wurde gelöscht.";
            }
            AbteilungenGeaendert?.Invoke(this, EventArgs.Empty);
        });
    }

    /// <summary>
    /// Führt einen Aufruf an die API aus: sperrt solange die Buttons und schreibt einen Fehler
    /// (z. B. 409 „Eine Abteilung mit dem Namen ... gibt es bereits.“) rot in die Statuszeile.
    /// Bei 404 (die Abteilung wurde inzwischen gelöscht) wird außerdem die Liste neu geladen.
    /// </summary>
    private async Task AusfuehrenAsync(Func<Task> aktion)
    {
        _arbeitet = true;
        // WPF fragt CanExecute sonst erst bei der nächsten Eingabe neu ab;
        // so werden die Buttons sofort gesperrt und am Ende sofort wieder frei.
        CommandManager.InvalidateRequerySuggested();
        try
        {
            await aktion();
        }
        catch (ApiException ex)
        {
            ZeigeFehler(ex.Message);

            if (ex.StatusCode == 404)
            {
                // Die Abteilung gibt es nicht mehr: Liste neu laden, damit sie verschwindet
                // (das leert über die Auswahl auch das Formular), und die Auswahllisten
                // der Mitarbeiter-Registerkarte aktualisieren. LadenAsync lässt die
                // Fehlermeldung stehen, solange das Laden gelingt.
                await LadenAsync();
                AbteilungenGeaendert?.Invoke(this, EventArgs.Empty);
            }
        }
        finally
        {
            _arbeitet = false;
            CommandManager.InvalidateRequerySuggested();
        }
    }
}
