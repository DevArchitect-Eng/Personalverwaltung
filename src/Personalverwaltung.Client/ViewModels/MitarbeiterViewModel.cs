using System.Collections.ObjectModel;
using System.Windows.Input;
using Personalverwaltung.Client.Commands;
using Personalverwaltung.Client.Services;
using Personalverwaltung.Shared.Dtos;

namespace Personalverwaltung.Client.ViewModels;

/// <summary>
/// ViewModel der Registerkarte „Mitarbeiter“ (US-01 bis US-04, US-06, Kapitel 9, Diagramm 06).
/// Links Filter (Suchtext, Abteilung) und die Liste, rechts das Formular mit allen Feldern,
/// unten die Buttons Neu, Speichern, Abbrechen und Löschen sowie die Statuszeile.
/// </summary>
/// <remarks>
/// Das Formular arbeitet nicht direkt auf dem Datensatz in der Liste, sondern auf einer Kopie
/// (den Eigenschaften <see cref="Vorname"/>, <see cref="Nachname"/> usw.). So verändert eine
/// Eingabe die Liste erst nach dem Speichern, und Abbrechen kann den gespeicherten Stand einfach
/// wieder ins Formular holen (US-03).
/// </remarks>
public class MitarbeiterViewModel : StatusViewModelBase
{
    // Id des Eintrags „Alle“ in der Filter-Auswahlliste. Echte Ids beginnen in der Datenbank bei 1.
    private const int AlleId = 0;

    // Zugriff auf die API; kommt vom MainViewModel.
    private readonly IApiClient _api;

    private MitarbeiterDto? _ausgewaehlt;

    // Der Mitarbeiter, zu dem das Formular gehört (null = „Neu“). Meist ist das der in der Liste
    // Ausgewählte. Blendet ein Filter ihn aus, gibt es keine Listenauswahl mehr, das Formular
    // gehört aber weiter zu ihm: So bleiben ungespeicherte Eingaben erhalten, und Speichern
    // ändert ihn weiter, statt einen neuen Mitarbeiter anzulegen.
    private MitarbeiterDto? _bearbeitet;

    private string _suchtext = string.Empty;
    private AbteilungDto? _filterAbteilung;

    // Felder des Formulars (die Kopie, siehe Klassenbeschreibung).
    private string _vorname = string.Empty;
    private string _nachname = string.Empty;
    private string _email = string.Empty;
    private string _position = string.Empty;
    private int? _abteilungId;
    private DateTime? _eintrittsdatum;
    private string _urlaubstage = string.Empty;

    // true, solange ein Aufruf an die API läuft (Speichern, Löschen). Dann sind die Buttons
    // deaktiviert, damit z. B. ein Doppelklick auf Speichern den Mitarbeiter nicht zweimal anlegt.
    private bool _arbeitet;

    // true, während AbteilungenLadenAsync die Auswahllisten neu füllt. Leeren der Listen setzt
    // über das Binding die Filter-Auswahl zurück; das soll die Liste nicht jedes Mal neu laden.
    private bool _abteilungenWerdenGeladen;

    // true, während LadenAsync die Mitarbeiterliste neu füllt. Leeren der Liste setzt über das
    // Binding des DataGrids die Auswahl auf null; das soll das Formular nicht leeren.
    private bool _listeWirdGefuellt;

    // Zählt jede Anfrage der Mitarbeiterliste. Beim Tippen im Suchfeld laufen mehrere Anfragen
    // kurz nacheinander; kommt eine ältere Antwort erst nach einer neueren an, wird sie verworfen.
    // Sonst könnte die Liste am Ende zu einem veralteten Suchtext passen.
    private int _ladeNummer;

    public MitarbeiterViewModel(IApiClient api)
    {
        _api = api;

        // Die Befehle rufen async-Methoden auf (siehe RelayCommand). Die zweite Lambda-Funktion
        // entscheidet jeweils, ob der Button gerade aktiv ist.
        NeuCommand = new RelayCommand(_ => Neu(), _ => !_arbeitet);
        // Speichern prüft die Pflichtfelder bewusst nicht selbst: Fehlt etwas, antwortet die API
        // mit 400, und die Meldung erscheint in der Statuszeile. Das hält den Client einfach.
        SpeichernCommand = new RelayCommand(async _ => await SpeichernAsync(), _ => !_arbeitet);
        AbbrechenCommand = new RelayCommand(_ => Abbrechen(), _ => !_arbeitet);
        // Löschen nur, wenn in der Liste ein Mitarbeiter ausgewählt ist (US-04).
        LoeschenCommand = new RelayCommand(async _ => await LoeschenAsync(),
            _ => !_arbeitet && Ausgewaehlt is not null);
    }

    /// <summary>
    /// Wird ausgelöst, nachdem ein Mitarbeiter angelegt, geändert oder gelöscht wurde.
    /// Das MainViewModel hängt sich daran und lässt die Registerkarte „Abteilungen“ neu laden,
    /// damit dort die Anzahl Mitarbeiter je Abteilung stimmt.
    /// </summary>
    public event EventHandler? MitarbeiterGeaendert;

    /// <summary>Die Liste links, sortiert nach Nachname (sortiert liefert sie schon die API).</summary>
    public ObservableCollection<MitarbeiterDto> Mitarbeiter { get; } = new();

    /// <summary>
    /// Der in der Liste ausgewählte Mitarbeiter oder <c>null</c> (keine Auswahl bzw. „Neu“).
    /// Wählt der Benutzer einen Mitarbeiter in der Liste aus, füllt das Formular mit seinen Daten.
    /// Beim Neuladen der Liste entscheidet LadenAsync selbst, ob das Formular neu gefüllt wird.
    /// </summary>
    public MitarbeiterDto? Ausgewaehlt
    {
        get => _ausgewaehlt;
        set
        {
            if (SetProperty(ref _ausgewaehlt, value) && !_listeWirdGefuellt)
            {
                FormularFuellen(value);
            }
        }
    }

    /// <summary>
    /// Suchtext für Vor- oder Nachname (US-06). Jede Änderung, also jeder Tastendruck,
    /// lädt die Liste neu; bei bis zu 1.000 Mitarbeitern ist das schnell genug.
    /// </summary>
    public string Suchtext
    {
        get => _suchtext;
        set
        {
            if (SetProperty(ref _suchtext, value))
            {
                // "_ =": Der Setter kann nicht warten; Fehler zeigt LadenAsync selbst in der Statuszeile.
                _ = LadenAsync(_bearbeitet?.Id);
            }
        }
    }

    /// <summary>
    /// Die im Filter gewählte Abteilung (US-06). Der Eintrag „Alle“ hat die Id 0 und filtert nicht.
    /// Jede Änderung lädt die Liste neu.
    /// </summary>
    public AbteilungDto? FilterAbteilung
    {
        get => _filterAbteilung;
        set
        {
            if (SetProperty(ref _filterAbteilung, value) && !_abteilungenWerdenGeladen)
            {
                _ = LadenAsync(_bearbeitet?.Id);
            }
        }
    }

    /// <summary>Auswahlliste des Filters: zuerst „Alle“, danach alle Abteilungen.</summary>
    public ObservableCollection<AbteilungDto> FilterAbteilungen { get; } = new();

    /// <summary>Auswahlliste „Abteilung“ im Formular (ohne „Alle“).</summary>
    public ObservableCollection<AbteilungDto> Abteilungen { get; } = new();

    /// <summary>Formularfeld „Vorname“.</summary>
    public string Vorname
    {
        get => _vorname;
        set => SetProperty(ref _vorname, value);
    }

    /// <summary>Formularfeld „Nachname“.</summary>
    public string Nachname
    {
        get => _nachname;
        set => SetProperty(ref _nachname, value);
    }

    /// <summary>Formularfeld „E-Mail“.</summary>
    public string Email
    {
        get => _email;
        set => SetProperty(ref _email, value);
    }

    /// <summary>Formularfeld „Position“ (optional; leer wird in der API zu null).</summary>
    public string Position
    {
        get => _position;
        set => SetProperty(ref _position, value);
    }

    /// <summary>
    /// Formularfeld „Abteilung“: die Id der in der Auswahlliste gewählten Abteilung,
    /// <c>null</c> wenn keine gewählt ist. Die ComboBox bindet über SelectedValuePath="Id" daran.
    /// </summary>
    public int? AbteilungId
    {
        get => _abteilungId;
        set => SetProperty(ref _abteilungId, value);
    }

    /// <summary>
    /// Formularfeld „Eintrittsdatum“. Der DatePicker arbeitet mit DateTime, die API mit DateOnly;
    /// umgewandelt wird beim Füllen des Formulars und beim Speichern.
    /// </summary>
    public DateTime? Eintrittsdatum
    {
        get => _eintrittsdatum;
        set => SetProperty(ref _eintrittsdatum, value);
    }

    /// <summary>
    /// Formularfeld „Urlaubstage“ (Pflicht, 0 bis 100, R7). Bewusst ein Text und keine Zahl: Bei einer
    /// Zahl würde WPF eine Eingabe wie „abc“ nicht ins ViewModel übernehmen, und Speichern schickte
    /// still den alten Wert. So prüft <see cref="SpeichernAsync"/> den Text und meldet den Fehler.
    /// </summary>
    public string Urlaubstage
    {
        get => _urlaubstage;
        set => SetProperty(ref _urlaubstage, value);
    }

    /// <summary>Leert das Formular für einen neuen Mitarbeiter.</summary>
    public ICommand NeuCommand { get; }

    /// <summary>Legt den Mitarbeiter an (POST) oder ändert den ausgewählten (PUT).</summary>
    public ICommand SpeichernCommand { get; }

    /// <summary>Verwirft die Eingaben und zeigt wieder den gespeicherten Stand.</summary>
    public ICommand AbbrechenCommand { get; }

    /// <summary>Löscht den ausgewählten Mitarbeiter samt seiner Urlaubsanträge.</summary>
    public ICommand LoeschenCommand { get; }

    /// <summary>
    /// Lädt die Abteilungen für beide Auswahllisten und danach die Mitarbeiterliste.
    /// Wird beim Programmstart vom MainViewModel aufgerufen (so wird die Liste beim Start geladen, US-01)
    /// und erneut, sobald in der Registerkarte „Abteilungen“ etwas gespeichert oder gelöscht wurde (US-05).
    /// Die Mitarbeiterliste wird dabei mitgeladen, weil sie den Namen der Abteilung anzeigt.
    /// </summary>
    public async Task AbteilungenLadenAsync()
    {
        List<AbteilungDto> abteilungen;
        try
        {
            abteilungen = await _api.GetAbteilungenAsync();
        }
        catch (ApiException ex)
        {
            // Z. B. API nicht gestartet (TF-17): Meldung anzeigen statt abstürzen.
            ZeigeFehler(ex.Message);
            return;
        }

        // Bisherige Auswahl merken: Leeren der Listen setzt sie über die Bindings zurück.
        var filterId = FilterAbteilung?.Id ?? AlleId;
        var formularAbteilungId = AbteilungId;

        _abteilungenWerdenGeladen = true;
        try
        {
            Abteilungen.Clear();
            FilterAbteilungen.Clear();
            FilterAbteilungen.Add(new AbteilungDto { Id = AlleId, Name = "Alle" });
            foreach (var abteilung in abteilungen)
            {
                Abteilungen.Add(abteilung);
                FilterAbteilungen.Add(abteilung);
            }

            // Auswahl über die Id wiederherstellen (es sind neue Objekte).
            // Gibt es die Abteilung im Filter nicht mehr, steht der Filter wieder auf „Alle“.
            FilterAbteilung = FilterAbteilungen.FirstOrDefault(a => a.Id == filterId) ?? FilterAbteilungen[0];
            // Wurde die Abteilung inzwischen gelöscht, ist im Formular keine mehr gewählt.
            AbteilungId = Abteilungen.Any(a => a.Id == formularAbteilungId) ? formularAbteilungId : null;
            // Auch bei unverändertem Wert melden, damit die ComboBox im Formular den Eintrag
            // in der neu gefüllten Liste wieder auswählt.
            OnPropertyChanged(nameof(AbteilungId));
        }
        finally
        {
            _abteilungenWerdenGeladen = false;
        }

        await LadenAsync(_bearbeitet?.Id);
    }

    /// <summary>
    /// Lädt die Mitarbeiterliste neu; Auswahl und Eingaben im Formular bleiben erhalten.
    /// Das MainViewModel ruft das auf, wenn in der Registerkarte „Urlaubsanträge“ ein Antrag genehmigt
    /// oder gelöscht wurde: Dann hat sich der Resturlaub in der Liste geändert (R7).
    /// </summary>
    public Task ListeNeuLadenAsync() => LadenAsync(_bearbeitet?.Id);

    /// <summary>
    /// Lädt die Mitarbeiterliste mit den aktuellen Filtern (GET /api/mitarbeiter?suche=&amp;abteilungId=).
    /// </summary>
    /// <param name="auswaehlenId">Id des Mitarbeiters, der danach ausgewählt sein soll, sonst keine Auswahl.</param>
    /// <returns>true, wenn die Liste geladen wurde; false bei einem Fehler (steht dann in der Statuszeile).</returns>
    private async Task<bool> LadenAsync(int? auswaehlenId = null)
    {
        var nummer = ++_ladeNummer;

        // Leerer Suchtext und „Alle“ bedeuten: nicht filtern (null an den ApiClient).
        string? suche = string.IsNullOrWhiteSpace(Suchtext) ? null : Suchtext;
        int? abteilungId = FilterAbteilung is { Id: > AlleId } filter ? filter.Id : null;

        try
        {
            var mitarbeiter = await _api.GetMitarbeiterAsync(suche, abteilungId);

            if (nummer != _ladeNummer)
            {
                // Inzwischen wurde neu geladen (z. B. weitergetippt); diese Antwort ist veraltet.
                // Kein Fehler, deshalb true.
                return true;
            }

            var vorherId = _bearbeitet?.Id;

            _listeWirdGefuellt = true;
            try
            {
                Mitarbeiter.Clear();
                foreach (var m in mitarbeiter)
                {
                    Mitarbeiter.Add(m);
                }

                // Auswahl über die Id suchen (es sind neue Objekte). Ist der Mitarbeiter durch den
                // Filter ausgeblendet, gibt es danach keine Auswahl.
                Ausgewaehlt = Mitarbeiter.FirstOrDefault(m => m.Id == auswaehlenId);
            }
            finally
            {
                _listeWirdGefuellt = false;
            }

            // Das Formular nur neu füllen, wenn danach ein anderer Mitarbeiter ausgewählt ist.
            // Ist es derselbe, bleiben die Eingaben im Formular erhalten, z. B. wenn die Liste
            // beim Tippen im Suchfeld neu geladen wird; nur die Kopie für „Abbrechen“ wird erneuert.
            // Ist niemand ausgewählt (Filter blendet den Mitarbeiter aus), bleibt das Formular
            // unverändert, damit ungespeicherte Eingaben nicht verloren gehen.
            if (Ausgewaehlt is not null)
            {
                if (Ausgewaehlt.Id != vorherId)
                {
                    FormularFuellen(Ausgewaehlt);
                }
                else
                {
                    _bearbeitet = Ausgewaehlt;
                }
            }
            return true;
        }
        catch (ApiException ex)
        {
            if (nummer != _ladeNummer)
            {
                // Fehler einer veralteten Anfrage: Die neuere zählt, keine Meldung.
                return true;
            }
            ZeigeFehler(ex.Message);
            return false;
        }
    }

    private void Neu()
    {
        // Ohne Auswahl legt Speichern einen neuen Mitarbeiter an.
        Ausgewaehlt = null;
        FormularFuellen(null);
        Statusmeldung = "Neuer Mitarbeiter: Daten eingeben und speichern.";
    }

    private void Abbrechen()
    {
        // Gespeicherten Stand wiederherstellen; bei „Neu“ ist das ein leeres Formular.
        FormularFuellen(_bearbeitet);
        Statusmeldung = "Änderungen verworfen.";
    }

    /// <summary>
    /// Überträgt einen Mitarbeiter in die Formularfelder (als Kopie); <c>null</c> leert das Formular.
    /// </summary>
    private void FormularFuellen(MitarbeiterDto? mitarbeiter)
    {
        _bearbeitet = mitarbeiter;
        Vorname = mitarbeiter?.Vorname ?? string.Empty;
        Nachname = mitarbeiter?.Nachname ?? string.Empty;
        Email = mitarbeiter?.Email ?? string.Empty;
        Position = mitarbeiter?.Position ?? string.Empty;
        AbteilungId = mitarbeiter?.AbteilungId;
        // DateOnly → DateTime für den DatePicker (Uhrzeit 00:00).
        Eintrittsdatum = mitarbeiter?.Eintrittsdatum.ToDateTime(TimeOnly.MinValue);
        Urlaubstage = mitarbeiter?.Urlaubstage.ToString() ?? string.Empty;
    }

    private async Task SpeichernAsync()
    {
        // Urlaubstage: Ein leeres Feld wird zu null, die API meldet dann das Pflichtfeld (400).
        // Nur Text, der keine ganze Zahl ist, prüft der Client selbst: Er lässt sich gar nicht als Zahl senden.
        int? urlaubstage = null;
        if (!string.IsNullOrWhiteSpace(Urlaubstage))
        {
            if (!int.TryParse(Urlaubstage.Trim(), out var tage))
            {
                ZeigeFehler("Die Urlaubstage müssen eine ganze Zahl sein.");
                return;
            }
            urlaubstage = tage;
        }

        // Die Formularfelder als DTO. Fehlende Pflichtfelder prüft die API (Antwort 400).
        var dto = new MitarbeiterSpeichernDto
        {
            Vorname = Vorname,
            Nachname = Nachname,
            Email = Email,
            Position = Position,
            // Kein Datum gewählt → null; die API meldet dann „Das Eintrittsdatum ist ein Pflichtfeld.“
            Eintrittsdatum = Eintrittsdatum is { } datum ? DateOnly.FromDateTime(datum) : null,
            // Über 100 oder unter 0 lehnt die API ab („Die Urlaubstage müssen zwischen 0 und 100 liegen.“),
            // unter die schon genehmigten Tage mit 409 (R7).
            Urlaubstage = urlaubstage,
            // 0 heißt „keine Abteilung gewählt“; die API meldet dann „Die Abteilung ist ein Pflichtfeld.“
            AbteilungId = AbteilungId ?? 0
        };

        await AusfuehrenAsync(async () =>
        {
            int id;
            if (_bearbeitet is null)
            {
                // Kein Mitarbeiter im Formular („Neu“): neu anlegen. Die API gibt ihn mit der neuen Id zurück.
                var neu = await _api.CreateMitarbeiterAsync(dto);
                id = neu.Id;
            }
            else
            {
                // Vorhandenen Mitarbeiter ändern (auch wenn ihn der Filter gerade ausblendet).
                id = _bearbeitet.Id;
                await _api.UpdateMitarbeiterAsync(id, dto);
            }

            // Liste neu laden, damit Daten und Sortierung stimmen, und den Datensatz auswählen (US-02).
            if (await LadenAsync(id))
            {
                var name = $"{dto.Vorname} {dto.Nachname}";
                if (Ausgewaehlt is not null)
                {
                    Statusmeldung = $"Mitarbeiter „{name}“ wurde gespeichert.";
                }
                else
                {
                    // Passt der Mitarbeiter nicht zum Filter, steht er nicht in der Liste.
                    // Das Formular wird geleert, damit ein zweites Speichern ihn nicht doppelt anlegt.
                    FormularFuellen(null);
                    Statusmeldung = $"Mitarbeiter „{name}“ wurde gespeichert, wird aber durch den Filter ausgeblendet.";
                }
            }
            MitarbeiterGeaendert?.Invoke(this, EventArgs.Empty);
        });
    }

    private async Task LoeschenAsync()
    {
        if (Ausgewaehlt is null)
        {
            return;
        }

        var mitarbeiter = Ausgewaehlt;

        // Sicherheitsabfrage (TF-18): Bei „Nein“ passiert nichts, auch kein Aufruf der API.
        // Der Hinweis nennt die Folge, die man der Schaltfläche nicht ansieht (CASCADE).
        if (!LoeschenBestaetigen($"den Mitarbeiter „{mitarbeiter.Vorname} {mitarbeiter.Nachname}“",
                "Seine Urlaubsanträge werden ebenfalls gelöscht."))
        {
            return;
        }

        await AusfuehrenAsync(async () =>
        {
            // Die API löscht die Urlaubsanträge des Mitarbeiters mit (CASCADE, US-04).
            await _api.DeleteMitarbeiterAsync(mitarbeiter.Id);

            // Formular leeren (der Mitarbeiter gibt es nicht mehr) und Liste neu laden (US-04).
            FormularFuellen(null);
            if (await LadenAsync())
            {
                Statusmeldung = $"Mitarbeiter „{mitarbeiter.Vorname} {mitarbeiter.Nachname}“ wurde gelöscht.";
            }
            MitarbeiterGeaendert?.Invoke(this, EventArgs.Empty);
        });
    }

    /// <summary>
    /// Führt einen Aufruf an die API aus: sperrt solange die Buttons und schreibt einen Fehler
    /// (z. B. 400 bei fehlenden Pflichtfeldern oder 409 bei schon vergebener E-Mail) rot in die Statuszeile.
    /// Bei 404 (der Mitarbeiter wurde inzwischen gelöscht) wird außerdem die Liste neu geladen.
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
                // Den Mitarbeiter gibt es nicht mehr: Er gehört nicht mehr zum Formular (sonst würde
                // ein weiteres Speichern wieder 404 liefern). Die eingetippten Werte bleiben aber
                // stehen, damit sie nicht verloren gehen; Speichern legt jetzt einen neuen Mitarbeiter an.
                // Danach Liste neu laden, damit der gelöschte verschwindet.
                // LadenAsync lässt die Fehlermeldung stehen, solange das Laden gelingt.
                _bearbeitet = null;
                await LadenAsync();
                MitarbeiterGeaendert?.Invoke(this, EventArgs.Empty);
            }
        }
        finally
        {
            _arbeitet = false;
            CommandManager.InvalidateRequerySuggested();
        }
    }
}
