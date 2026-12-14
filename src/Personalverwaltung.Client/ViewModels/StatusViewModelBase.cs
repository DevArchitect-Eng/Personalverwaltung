using System.Windows.Threading;

namespace Personalverwaltung.Client.ViewModels;

/// <summary>
/// Basisklasse für die ViewModels der Registerkarten. Sie bringt die Statuszeile mit
/// (<see cref="Statusmeldung"/>), die jede Meldung nach <see cref="Anzeigedauer"/> von selbst wieder leert.
/// So bleibt z. B. eine Fehlermeldung nicht ewig stehen, sondern verschwindet nach ein paar Sekunden.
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
}
