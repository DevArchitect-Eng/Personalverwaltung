using System.Windows;
using System.Windows.Threading;

namespace Personalverwaltung.Client.ViewModels;

/// <summary>
/// Basisklasse für die ViewModels der Registerkarten. Sie bringt die Statuszeile mit
/// (<see cref="Statusmeldung"/>), die jede Meldung nach <see cref="Anzeigedauer"/> von selbst wieder leert.
/// So bleibt z. B. eine Fehlermeldung nicht ewig stehen, sondern verschwindet nach ein paar Sekunden.
/// Außerdem enthält sie, was alle Registerkarten gleich machen: Fehler anzeigen (<see cref="ZeigeFehler"/>,
/// in der View rot) und vor dem Löschen nachfragen (<see cref="LoeschenBestaetigen"/>).
/// </summary>
/// <remarks>
/// Das ViewModel muss auf dem Oberflächen-Thread erzeugt werden (so macht es App.xaml.cs mit dem
/// MainViewModel): Der Timer gehört zum Dispatcher des erzeugenden Threads. Auf einem Thread ohne
/// laufenden Dispatcher würde er nie auslösen, und die Meldung bliebe stehen.
/// </remarks>
public abstract class StatusViewModelBase : ViewModelBase
{
    /// <summary>So lange bleibt eine Meldung in der Statuszeile stehen.</summary>
    private static readonly TimeSpan Anzeigedauer = TimeSpan.FromSeconds(5);

    // Der DispatcherTimer läuft auf dem Oberflächen-Thread. Deshalb darf sein Tick-Ereignis
    // die Eigenschaft ändern, ohne dass wir uns um Threads kümmern müssen.
    private readonly DispatcherTimer _leerenTimer;

    private string _statusmeldung = string.Empty;
    private bool _statusIstFehler;

    protected StatusViewModelBase()
    {
        _leerenTimer = new DispatcherTimer { Interval = Anzeigedauer };
        _leerenTimer.Tick += (_, _) => Statusmeldung = string.Empty;
    }

    /// <summary>
    /// Text der Statuszeile unten in der Registerkarte, z. B. eine Erfolgs- oder Fehlermeldung.
    /// Nach <see cref="Anzeigedauer"/> wird sie automatisch geleert.
    /// </summary>
    public string Statusmeldung
    {
        get => _statusmeldung;
        set
        {
            SetProperty(ref _statusmeldung, value);

            // Eine normale Zuweisung ist immer eine Erfolgs- oder Hinweismeldung. Fehler setzen
            // StatusIstFehler erst danach in ZeigeFehler wieder auf true.
            StatusIstFehler = false;

            // Bei jeder Zuweisung den Timer neu starten (auch bei gleichem Text, z. B. wenn
            // derselbe Fehler zweimal hintereinander auftritt). So verschwindet eine neue
            // Meldung nie vorzeitig, weil noch der Timer der alten läuft.
            // Stop() ist auch beim Leeren nötig: Das Tick-Ereignis ruft diesen Setter selbst auf,
            // ein DispatcherTimer würde sonst weiter alle 5 Sekunden feuern.
            _leerenTimer.Stop();
            if (!string.IsNullOrEmpty(value))
            {
                _leerenTimer.Start();
            }
        }
    }

    /// <summary>
    /// true, wenn <see cref="Statusmeldung"/> ein Fehler ist. Die View färbt den Text dann rot,
    /// damit man Fehler von Erfolgsmeldungen unterscheiden kann (NF-01).
    /// </summary>
    public bool StatusIstFehler
    {
        get => _statusIstFehler;
        private set => SetProperty(ref _statusIstFehler, value);
    }

    /// <summary>
    /// Zeigt einen Fehler in der Statuszeile (rot), z. B. die Meldung einer <c>ApiException</c>.
    /// </summary>
    protected void ZeigeFehler(string meldung)
    {
        Statusmeldung = meldung;
        // Nach der Zuweisung, weil der Setter von Statusmeldung das Kennzeichen zurücksetzt.
        StatusIstFehler = true;
    }

    /// <summary>
    /// Sicherheitsabfrage vor dem Löschen (TF-18): ein Fenster mit Ja und Nein, in dem der Name des
    /// Datensatzes steht. „Nein“ (oder Schließen des Fensters) lässt alles unverändert.
    /// </summary>
    /// <param name="beschreibung">Was gelöscht wird, z. B. „Mitarbeiter „Anna Beispiel““.</param>
    /// <param name="hinweis">Optionaler zweiter Absatz, z. B. dass auch abhängige Daten verschwinden.</param>
    /// <returns>true, wenn der Benutzer „Ja“ gewählt hat.</returns>
    /// <remarks>
    /// Die MessageBox wird hier direkt aufgerufen. Das ist für MVVM nicht ganz sauber (ein ViewModel
    /// kennt dann ein Fenster), aber für dieses Projekt einfach und ausreichend: Es gibt keine
    /// Oberflächentests, und eine eigene Schnittstelle dafür wäre eine unnötige Abstraktion.
    /// Weil die Methode in der Basisklasse steht, nutzen alle Registerkarten dieselbe Abfrage.
    /// </remarks>
    protected static bool LoeschenBestaetigen(string beschreibung, string? hinweis = null)
    {
        var text = $"Soll {beschreibung} wirklich gelöscht werden?";
        if (!string.IsNullOrEmpty(hinweis))
        {
            text += Environment.NewLine + Environment.NewLine + hinweis;
        }

        var antwort = MessageBox.Show(
            text, "Löschen bestätigen",
            MessageBoxButton.YesNo, MessageBoxImage.Warning,
            // Voreingestellt ist „Nein“: Ein versehentliches Enter löscht nichts.
            MessageBoxResult.No);

        return antwort == MessageBoxResult.Yes;
    }
}
