using System.Collections.ObjectModel;
using System.Windows.Input;
using Personalverwaltung.Client.Commands;
using Personalverwaltung.Client.Services;
using Personalverwaltung.Shared.Dtos;
using Personalverwaltung.Shared.Enums;

namespace Personalverwaltung.Client.ViewModels;

/// <summary>
/// ViewModel der Registerkarte „Urlaubsanträge“ (US-07, Kapitel 9, Diagramm 06).
/// Links der Statusfilter und die Liste, rechts das Formular (Mitarbeiter, Von, Bis, Kommentar),
/// unten die Buttons Neu, Speichern, Abbrechen, Löschen, Genehmigen und Ablehnen sowie die Statuszeile.
/// </summary>
/// <remarks>
/// Wie in der Registerkarte „Mitarbeiter“ arbeitet das Formular auf einer Kopie
/// (<see cref="MitarbeiterId"/>, <see cref="Startdatum"/> usw.), nicht auf dem Antrag in der Liste.
/// Eine Eingabe ändert die Liste also erst nach dem Speichern, und Abbrechen holt den gespeicherten
/// Stand einfach wieder ins Formular.
/// <para>
/// Geschäftsregeln (Ende vor Start, Überschneidung, nur „Beantragt“ änderbar) prüft die API.
/// Der Client sperrt nur die Felder und Buttons, die im aktuellen Status ohnehin abgelehnt würden,
/// und zeigt sonst die Meldung der API in der Statuszeile.
/// </para>
/// </remarks>
public class UrlaubViewModel : StatusViewModelBase
{
    // Zugriff auf die API; kommt vom MainViewModel.
    private readonly IApiClient _api;

    private UrlaubsantragDto? _ausgewaehlt;

    // Der Antrag, zu dem das Formular gehört (null = „Neu“). Meist ist das der in der Liste
    // Ausgewählte. Blendet der Statusfilter ihn aus, gehört das Formular trotzdem weiter zu ihm,
    // damit Speichern ihn ändert statt einen neuen Antrag anzulegen (wie bei den Mitarbeitern).
    private UrlaubsantragDto? _bearbeitet;

    private StatusFilter _filterStatus;
    private bool _registerkarteAktiv;

    // Felder des Formulars (die Kopie, siehe Klassenbeschreibung).
    private int? _mitarbeiterId;
    private DateTime? _startdatum;
    private DateTime? _enddatum;
    private string _kommentar = string.Empty;

    // true, solange ein Aufruf an die API läuft (siehe Eigenschaft Arbeitet).
    private bool _arbeitet;

    // true, während LadenAsync die Liste neu füllt. Leeren der Liste setzt über das Binding des
    // DataGrids die Auswahl auf null; das soll das Formular nicht leeren.
    private bool _listeWirdGefuellt;

    // Zählt jede Anfrage der Antragsliste. Kommt die Antwort einer älteren Anfrage erst nach einer
    // neueren an (z. B. beim schnellen Wechsel des Filters), wird sie verworfen.
    private int _ladeNummer;

    public UrlaubViewModel(IApiClient api)
    {
        _api = api;

        // Auswahl des Statusfilters: „Alle“ (kein Filter) und die drei Status aus dem Enum.
        StatusFilterListe =
        [
            new StatusFilter("Alle", null),
            new StatusFilter("Beantragt", UrlaubsStatus.Beantragt),
            new StatusFilter("Genehmigt", UrlaubsStatus.Genehmigt),
            new StatusFilter("Abgelehnt", UrlaubsStatus.Abgelehnt)
        ];
        // Direkt ins Feld statt über die Eigenschaft: Beim Erzeugen soll noch nichts geladen werden.
        _filterStatus = StatusFilterListe[0];

        // Die zweite Lambda-Funktion entscheidet jeweils, ob der Button gerade aktiv ist.
        NeuCommand = new RelayCommand(_ => Neu(), _ => !_arbeitet);
        // Speichern nur, solange das Formular bearbeitbar ist (neuer oder beantragter Antrag).
        // Pflichtfelder und Zeitraum prüft die API (400/409), die Meldung erscheint in der Statuszeile.
        SpeichernCommand = new RelayCommand(async _ => await SpeichernAsync(), _ => !_arbeitet && IstBearbeitbar);
        AbbrechenCommand = new RelayCommand(_ => Abbrechen(), _ => !_arbeitet);
        // Löschen ist in jedem Status erlaubt, braucht aber einen ausgewählten Antrag.
        LoeschenCommand = new RelayCommand(async _ => await LoeschenAsync(),
            _ => !_arbeitet && Ausgewaehlt is not null);
        // Genehmigen und Ablehnen nur bei einem ausgewählten Antrag im Status „Beantragt“;
        // bei anderen Status würde die API mit 409 antworten.
        GenehmigenCommand = new RelayCommand(async _ => await StatusAendernAsync(genehmigen: true),
            _ => !_arbeitet && Ausgewaehlt is { Status: UrlaubsStatus.Beantragt });
        AblehnenCommand = new RelayCommand(async _ => await StatusAendernAsync(genehmigen: false),
            _ => !_arbeitet && Ausgewaehlt is { Status: UrlaubsStatus.Beantragt });
    }

    /// <summary>
    /// Wird ausgelöst, nachdem ein Antrag genehmigt oder gelöscht wurde. Nur dann ändert sich der
    /// Resturlaub eines Mitarbeiters (R7): Beantragte und abgelehnte Anträge zählen nicht.
    /// Das MainViewModel hängt sich daran und lässt die Mitarbeiterliste neu laden.
    /// </summary>
    public event EventHandler? UrlaubGeaendert;

    /// <summary>Die Liste links, sortiert nach Startdatum (sortiert liefert sie schon die API).</summary>
    public ObservableCollection<UrlaubsantragDto> Antraege { get; } = new();

    /// <summary>
    /// Der in der Liste ausgewählte Antrag oder <c>null</c> (keine Auswahl bzw. „Neu“).
    /// Wählt der Benutzer einen Antrag in der Liste aus, füllt das Formular mit seinen Daten.
    /// </summary>
    public UrlaubsantragDto? Ausgewaehlt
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
    /// true, solange ein Aufruf an die API läuft (Speichern, Löschen, Genehmigen, Ablehnen).
    /// Dann sind die Buttons gesperrt, damit z. B. ein Doppelklick auf Speichern den Antrag nicht
    /// zweimal anlegt. Auch der Statusfilter ist gesperrt: Ein Filterwechsel würde die Liste
    /// währenddessen neu laden, und das Ergebnis des laufenden Aufrufs käme nicht mehr im Formular an.
    /// </summary>
    public bool Arbeitet
    {
        get => _arbeitet;
        private set => SetProperty(ref _arbeitet, value);
    }

    /// <summary>Einträge der Auswahlliste „Status“: zuerst „Alle“, danach die drei Status.</summary>
    public IReadOnlyList<StatusFilter> StatusFilterListe { get; }

    /// <summary>
    /// Der gewählte Statusfilter (US-07). Der Eintrag „Alle“ hat <c>Status = null</c> und filtert nicht.
    /// Jede Änderung lädt die Liste neu.
    /// </summary>
    public StatusFilter FilterStatus
    {
        get => _filterStatus;
        set
        {
            // null kommt nur vor, wenn die ComboBox ihre Auswahl verliert; dann gilt wieder „Alle“.
            if (SetProperty(ref _filterStatus, value ?? StatusFilterListe[0]))
            {
                // "_ =": Der Setter kann nicht warten; Fehler zeigt LadenAsync selbst in der Statuszeile.
                _ = LadenAsync(_bearbeitet?.Id);
            }
        }
    }

    /// <summary>Auswahlliste „Mitarbeiter“ im Formular, sortiert nach Nachname (von der API).</summary>
    public ObservableCollection<MitarbeiterDto> Mitarbeiter { get; } = new();

    /// <summary>
    /// true, solange die Registerkarte „Urlaubsanträge“ angezeigt wird. Das Hauptfenster bindet
    /// <c>TabItem.IsSelected</c> daran. Beim Wechsel auf die Registerkarte werden Mitarbeiter und
    /// Anträge neu geladen, damit Änderungen aus der Registerkarte „Mitarbeiter“ sichtbar sind
    /// (neuer Mitarbeiter in der Auswahl, geänderter Name, gelöschte Anträge eines gelöschten Mitarbeiters).
    /// </summary>
    public bool RegisterkarteAktiv
    {
        get => _registerkarteAktiv;
        set
        {
            if (SetProperty(ref _registerkarteAktiv, value) && value)
            {
                _ = AktualisierenAsync();
            }
        }
    }

    /// <summary>
    /// Formularfeld „Mitarbeiter“: die Id des in der Auswahlliste gewählten Mitarbeiters,
    /// <c>null</c> wenn keiner gewählt ist. Die ComboBox bindet über SelectedValuePath="Id" daran.
    /// </summary>
    public int? MitarbeiterId
    {
        get => _mitarbeiterId;
        set
        {
            if (SetProperty(ref _mitarbeiterId, value))
            {
                // Anderer Mitarbeiter gewählt: dessen Resturlaub anzeigen.
                OnPropertyChanged(nameof(ResturlaubAnzeige));
            }
        }
    }

    /// <summary>
    /// Resturlaub des im Formular gewählten Mitarbeiters, z. B. „25 von 30 Tagen“ (R7), damit man vor
    /// dem Speichern sieht, wie viel noch übrig ist. Leer, wenn kein Mitarbeiter gewählt ist.
    /// Der Wert kommt aus der Auswahlliste <see cref="Mitarbeiter"/>; die API berechnet ihn.
    /// </summary>
    public string ResturlaubAnzeige =>
        Mitarbeiter.FirstOrDefault(m => m.Id == MitarbeiterId) is { } mitarbeiter
            ? $"{mitarbeiter.Resturlaub} von {mitarbeiter.Urlaubstage} Tagen"
            : string.Empty;

    /// <summary>
    /// Formularfeld „Von“. Der DatePicker arbeitet mit DateTime, die API mit DateOnly;
    /// umgewandelt wird beim Füllen des Formulars und beim Speichern.
    /// </summary>
    public DateTime? Startdatum
    {
        get => _startdatum;
        set => SetProperty(ref _startdatum, value);
    }

    /// <summary>Formularfeld „Bis“ (siehe <see cref="Startdatum"/>).</summary>
    public DateTime? Enddatum
    {
        get => _enddatum;
        set => SetProperty(ref _enddatum, value);
    }

    /// <summary>Formularfeld „Kommentar“ (optional; leer wird in der API zu null).</summary>
    public string Kommentar
    {
        get => _kommentar;
        set => SetProperty(ref _kommentar, value);
    }

    /// <summary>
    /// true, wenn der Mitarbeiter im Formular gewählt werden darf. Das gilt nur für einen neuen Antrag;
    /// beim Ändern steht der Mitarbeiter fest (UrlaubsantragAendernDto hat keine MitarbeiterId).
    /// </summary>
    public bool MitarbeiterWaehlbar => _bearbeitet is null;

    /// <summary>
    /// true, wenn Von, Bis und Kommentar geändert und gespeichert werden dürfen: bei einem neuen Antrag
    /// und bei einem Antrag im Status „Beantragt“. Genehmigte und abgelehnte Anträge sind gesperrt.
    /// </summary>
    public bool IstBearbeitbar => _bearbeitet is null || _bearbeitet.Status == UrlaubsStatus.Beantragt;

    /// <summary>Leert das Formular für einen neuen Antrag.</summary>
    public ICommand NeuCommand { get; }

    /// <summary>Erfasst den Antrag (POST) oder ändert Zeitraum und Kommentar des vorhandenen (PUT).</summary>
    public ICommand SpeichernCommand { get; }

    /// <summary>Verwirft die Eingaben und zeigt wieder den gespeicherten Stand.</summary>
    public ICommand AbbrechenCommand { get; }

    /// <summary>Löscht den ausgewählten Antrag (in jedem Status) nach einer Sicherheitsabfrage.</summary>
    public ICommand LoeschenCommand { get; }

    /// <summary>Genehmigt den ausgewählten Antrag (nur im Status „Beantragt“).</summary>
    public ICommand GenehmigenCommand { get; }

    /// <summary>Lehnt den ausgewählten Antrag ab (nur im Status „Beantragt“).</summary>
    public ICommand AblehnenCommand { get; }

    /// <summary>
    /// Lädt die Mitarbeiter für die Auswahlliste und danach die Antragsliste.
    /// Wird bei jedem Wechsel auf die Registerkarte aufgerufen (siehe <see cref="RegisterkarteAktiv"/>).
    /// </summary>
    private async Task AktualisierenAsync()
    {
        if (!await MitarbeiterLadenAsync())
        {
            return;
        }

        // Wurde der Mitarbeiter des bearbeiteten Antrags gelöscht, hat die API seine Anträge mitgelöscht
        // (CASCADE). Das Formular gehört dann zu keinem Antrag mehr; sonst liefe Speichern auf 404.
        if (_bearbeitet is not null && Mitarbeiter.All(m => m.Id != _bearbeitet.MitarbeiterId))
        {
            FormularFuellen(null);
            Statusmeldung = "Der bearbeitete Urlaubsantrag wurde mit seinem Mitarbeiter gelöscht.";
        }

        await LadenAsync(_bearbeitet?.Id);
    }

    /// <summary>
    /// Lädt die Mitarbeiter für die Auswahlliste (GET /api/mitarbeiter). Sie enthalten auch den
    /// Resturlaub; deshalb wird die Liste nach Speichern, Genehmigen und Löschen ebenfalls neu geladen.
    /// </summary>
    /// <returns>true, wenn die Liste geladen wurde; false bei einem Fehler (steht dann in der Statuszeile).</returns>
    private async Task<bool> MitarbeiterLadenAsync()
    {
        List<MitarbeiterDto> mitarbeiter;
        try
        {
            mitarbeiter = await _api.GetMitarbeiterAsync();
        }
        catch (ApiException ex)
        {
            // Z. B. API nicht gestartet (TF-17): Meldung anzeigen statt abstürzen.
            ZeigeFehler(ex.Message);
            return false;
        }

        // Gewählten Mitarbeiter merken: Leeren der Liste setzt ihn über das Binding der ComboBox zurück.
        var formularMitarbeiterId = MitarbeiterId;

        Mitarbeiter.Clear();
        foreach (var m in mitarbeiter)
        {
            Mitarbeiter.Add(m);
        }

        // Wurde der Mitarbeiter inzwischen gelöscht, ist im Formular keiner mehr gewählt.
        MitarbeiterId = Mitarbeiter.Any(m => m.Id == formularMitarbeiterId) ? formularMitarbeiterId : null;
        // Auch bei unverändertem Wert melden, damit die ComboBox den Eintrag in der neu gefüllten
        // Liste wieder auswählt und der Resturlaub den neuen Stand zeigt.
        OnPropertyChanged(nameof(MitarbeiterId));
        OnPropertyChanged(nameof(ResturlaubAnzeige));
        return true;
    }

    /// <summary>
    /// Lädt die Antragsliste mit dem aktuellen Statusfilter (GET /api/urlaubsantraege?status=).
    /// </summary>
    /// <param name="auswaehlenId">Id des Antrags, der danach ausgewählt sein soll, sonst keine Auswahl.</param>
    /// <returns>true, wenn die Liste geladen wurde; false bei einem Fehler (steht dann in der Statuszeile).</returns>
    private async Task<bool> LadenAsync(int? auswaehlenId = null)
    {
        var nummer = ++_ladeNummer;

        try
        {
            // „Alle“ hat Status null: dann filtert die API nicht.
            var antraege = await _api.GetUrlaubsantraegeAsync(status: FilterStatus.Status);

            if (nummer != _ladeNummer)
            {
                // Inzwischen wurde neu geladen; diese Antwort ist veraltet. Kein Fehler, deshalb true.
                return true;
            }

            var vorherId = _bearbeitet?.Id;

            _listeWirdGefuellt = true;
            try
            {
                Antraege.Clear();
                foreach (var antrag in antraege)
                {
                    Antraege.Add(antrag);
                }

                // Auswahl über die Id suchen (es sind neue Objekte). Blendet der Filter den Antrag
                // aus, gibt es danach keine Auswahl.
                Ausgewaehlt = Antraege.FirstOrDefault(a => a.Id == auswaehlenId);
            }
            finally
            {
                _listeWirdGefuellt = false;
            }

            // Das Formular nur neu füllen, wenn danach ein anderer Antrag ausgewählt ist oder sich
            // sein Status geändert hat (dann ist er evtl. gesperrt, und die Eingaben ließen sich ohnehin
            // nicht mehr speichern). Sonst bleiben die Eingaben im Formular erhalten; nur die Kopie für
            // „Abbrechen“ wird erneuert. Ist keiner ausgewählt (Filter blendet ihn aus), bleibt das
            // Formular unverändert, damit ungespeicherte Eingaben nicht verloren gehen.
            if (Ausgewaehlt is not null)
            {
                if (Ausgewaehlt.Id != vorherId || Ausgewaehlt.Status != _bearbeitet?.Status)
                {
                    FormularFuellen(Ausgewaehlt);
                }
                else
                {
                    Bearbeiten(Ausgewaehlt);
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
        // Ohne Auswahl legt Speichern einen neuen Antrag an.
        Ausgewaehlt = null;
        FormularFuellen(null);
        Statusmeldung = "Neuer Urlaubsantrag: Mitarbeiter und Zeitraum eingeben und speichern.";
    }

    private void Abbrechen()
    {
        // Gespeicherten Stand wiederherstellen; bei „Neu“ ist das ein leeres Formular.
        FormularFuellen(_bearbeitet);
        Statusmeldung = "Änderungen verworfen.";
    }

    /// <summary>
    /// Merkt sich den Antrag, zu dem das Formular gehört, und meldet die davon abhängigen
    /// Eigenschaften, damit die View Felder und Buttons sperrt oder freigibt.
    /// </summary>
    private void Bearbeiten(UrlaubsantragDto? antrag)
    {
        _bearbeitet = antrag;
        OnPropertyChanged(nameof(MitarbeiterWaehlbar));
        OnPropertyChanged(nameof(IstBearbeitbar));
        // Speichern hängt an IstBearbeitbar; WPF soll das sofort neu abfragen.
        CommandManager.InvalidateRequerySuggested();
    }

    /// <summary>
    /// Überträgt einen Antrag in die Formularfelder (als Kopie); <c>null</c> leert das Formular.
    /// </summary>
    private void FormularFuellen(UrlaubsantragDto? antrag)
    {
        Bearbeiten(antrag);
        MitarbeiterId = antrag?.MitarbeiterId;
        // DateOnly → DateTime für den DatePicker (Uhrzeit 00:00).
        Startdatum = antrag?.Startdatum.ToDateTime(TimeOnly.MinValue);
        Enddatum = antrag?.Enddatum.ToDateTime(TimeOnly.MinValue);
        Kommentar = antrag?.Kommentar ?? string.Empty;
    }

    private async Task SpeichernAsync()
    {
        // Kein Datum gewählt → null; die API meldet dann z. B. „Das Startdatum ist ein Pflichtfeld.“
        DateOnly? start = Startdatum is { } s ? DateOnly.FromDateTime(s) : null;
        DateOnly? ende = Enddatum is { } e ? DateOnly.FromDateTime(e) : null;

        await AusfuehrenAsync(async () =>
        {
            int id;
            string name;
            if (_bearbeitet is null)
            {
                // Kein Antrag im Formular („Neu“): erfassen. Die API gibt ihn mit neuer Id und
                // Status „Beantragt“ zurück.
                var neu = await _api.CreateUrlaubsantragAsync(new UrlaubsantragErstellenDto
                {
                    // 0 heißt „kein Mitarbeiter gewählt“; die API meldet dann „Der Mitarbeiter ist ein Pflichtfeld.“
                    MitarbeiterId = MitarbeiterId ?? 0,
                    Startdatum = start,
                    Enddatum = ende,
                    Kommentar = Kommentar
                });
                id = neu.Id;
                name = neu.MitarbeiterName;
            }
            else
            {
                // Vorhandenen Antrag ändern: nur Zeitraum und Kommentar, der Mitarbeiter steht fest.
                id = _bearbeitet.Id;
                name = _bearbeitet.MitarbeiterName;
                await _api.UpdateUrlaubsantragAsync(id, new UrlaubsantragAendernDto
                {
                    Startdatum = start,
                    Enddatum = ende,
                    Kommentar = Kommentar
                });
            }

            // Liste neu laden (Werktage und Sortierung berechnet die API) und den Antrag auswählen.
            if (await LadenAsync(id))
            {
                if (Ausgewaehlt is not null)
                {
                    Statusmeldung = $"Urlaubsantrag von „{name}“ wurde gespeichert.";
                }
                else
                {
                    // Passt der Antrag nicht zum Filter (z. B. Filter „Genehmigt“), steht er nicht in
                    // der Liste. Das Formular wird geleert, damit ein zweites Speichern ihn nicht doppelt anlegt.
                    FormularFuellen(null);
                    Statusmeldung = $"Urlaubsantrag von „{name}“ wurde gespeichert, wird aber durch den Filter ausgeblendet.";
                }
                // Resturlaub neu laden, damit die Anzeige den aktuellen Stand der API zeigt.
                await MitarbeiterLadenAsync();
            }
        });
    }

    /// <summary>Genehmigt oder lehnt den ausgewählten Antrag ab und lädt danach die Liste neu.</summary>
    private async Task StatusAendernAsync(bool genehmigen)
    {
        if (Ausgewaehlt is null)
        {
            return;
        }

        var antrag = Ausgewaehlt;

        // Genehmigt wird der gespeicherte Stand. Weichen die Eingaben im Formular davon ab, gehen sie
        // verloren; das sagt die Statusmeldung danach dazu, damit es nicht unbemerkt passiert.
        var aenderungenVerworfen = _bearbeitet?.Id == antrag.Id
            && (Startdatum != antrag.Startdatum.ToDateTime(TimeOnly.MinValue)
                || Enddatum != antrag.Enddatum.ToDateTime(TimeOnly.MinValue)
                || Kommentar != (antrag.Kommentar ?? string.Empty));

        await AusfuehrenAsync(async () =>
        {
            if (genehmigen)
            {
                await _api.GenehmigenAsync(antrag.Id);
            }
            else
            {
                await _api.AblehnenAsync(antrag.Id);
            }

            if (await LadenAsync(antrag.Id))
            {
                // Formular mit dem neuen Stand füllen: Der Status ist jetzt nicht mehr „Beantragt“,
                // die Felder sind damit gesperrt. Blendet der Filter den Antrag aus (z. B. Filter
                // „Beantragt“), wird das Formular geleert.
                FormularFuellen(Ausgewaehlt);
                var ergebnis = genehmigen ? "genehmigt" : "abgelehnt";
                Statusmeldung = $"Urlaubsantrag von „{antrag.MitarbeiterName}“ wurde {ergebnis}."
                    + (aenderungenVerworfen ? " Nicht gespeicherte Änderungen im Formular wurden verworfen." : "");
                // Genehmigte Tage verringern den Resturlaub (R7): Anzeige neu laden.
                await MitarbeiterLadenAsync();
            }

            if (genehmigen)
            {
                UrlaubGeaendert?.Invoke(this, EventArgs.Empty);
            }
        });
    }

    private async Task LoeschenAsync()
    {
        if (Ausgewaehlt is null)
        {
            return;
        }

        var antrag = Ausgewaehlt;

        // Sicherheitsabfrage (TF-18): Bei „Nein“ passiert nichts, auch kein Aufruf der API.
        if (!LoeschenBestaetigen(
                $"der Urlaubsantrag von „{antrag.MitarbeiterName}“ " +
                $"({antrag.Startdatum:dd-MM-yyyy} bis {antrag.Enddatum:dd-MM-yyyy})"))
        {
            return;
        }

        await AusfuehrenAsync(async () =>
        {
            await _api.DeleteUrlaubsantragAsync(antrag.Id);

            // Formular leeren (den Antrag gibt es nicht mehr) und Liste neu laden (US-07).
            FormularFuellen(null);
            if (await LadenAsync())
            {
                Statusmeldung = $"Urlaubsantrag von „{antrag.MitarbeiterName}“ wurde gelöscht.";
                // War der Antrag genehmigt, sind seine Tage wieder frei (R7): Anzeige neu laden.
                await MitarbeiterLadenAsync();
            }
            UrlaubGeaendert?.Invoke(this, EventArgs.Empty);
        });
    }

    /// <summary>
    /// Führt einen Aufruf an die API aus: sperrt solange die Buttons und schreibt einen Fehler
    /// (z. B. 400 bei Ende vor Start oder 409 bei einer Überschneidung) rot in die Statuszeile.
    /// Bei 404 (Antrag oder Mitarbeiter wurde inzwischen gelöscht) werden außerdem Mitarbeiter
    /// und Liste neu geladen.
    /// </summary>
    private async Task AusfuehrenAsync(Func<Task> aktion)
    {
        Arbeitet = true;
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
                // Gibt es den Antrag nicht mehr, gehört er nicht mehr zum Formular (sonst würde ein
                // weiteres Speichern wieder 404 liefern). Die eingegebenen Werte bleiben stehen;
                // Speichern legt jetzt einen neuen Antrag an. Danach neu laden, damit Gelöschtes
                // verschwindet. Das Laden lässt die Fehlermeldung stehen, solange es gelingt.
                Bearbeiten(null);
                await AktualisierenAsync();
            }
        }
        finally
        {
            Arbeitet = false;
            CommandManager.InvalidateRequerySuggested();
        }
    }

    /// <summary>
    /// Ein Eintrag der Auswahlliste „Status“: der angezeigte Text und der Status, nach dem gefiltert wird
    /// (<c>null</c> bei „Alle“).
    /// </summary>
    /// <remarks>
    /// Ein eigener Eintrag statt direkt <c>UrlaubsStatus?</c>: Eine ComboBox kann einen Eintrag
    /// <c>null</c> nicht als „Alle“ anzeigen. Als record vergleicht er sich über seine Werte.
    /// </remarks>
    public record StatusFilter(string Text, UrlaubsStatus? Status);
}
