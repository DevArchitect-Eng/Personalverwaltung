using System.Globalization;
using System.Windows;
using Personalverwaltung.Client.ViewModels;
using Personalverwaltung.Client.Views;

namespace Personalverwaltung.Client;

/// <summary>
/// Einstiegspunkt der WPF-Anwendung. Stellt beim Start die Kultur ein, erzeugt das
/// MainViewModel und zeigt das Hauptfenster mit diesem ViewModel als DataContext.
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Zuerst die Kultur, damit schon das erste Fenster deutsch formatiert.
        KulturEinstellen();

        var hauptfenster = new MainWindow
        {
            DataContext = new MainViewModel()
        };
        hauptfenster.Show();
    }

    /// <summary>
    /// Deutsche Oberfläche (NF-01) mit Datumsformat dd-MM-yyyy wie in Datenbank und JSON.
    /// Grundlage ist de-DE (deutsche Monats- und Wochentagsnamen im DatePicker); nur das kurze
    /// Datumsformat wird von dd.MM.yyyy auf dd-MM-yyyy geändert. Der DatePicker zeigt und liest
    /// Datumswerte in diesem kurzen Format.
    ///
    /// Hinweis: FrameworkElement.Language wird bewusst nicht gesetzt. Sonst nähme der DatePicker
    /// wieder das unveränderte de-DE mit dd.MM.yyyy. Datumsspalten in einem DataGrid geben das
    /// Format deshalb selbst an: <c>Binding="{Binding Eintrittsdatum, StringFormat=dd-MM-yyyy}"</c>.
    /// </summary>
    private static void KulturEinstellen()
    {
        // Vorgefertigte Kulturen sind schreibgeschützt, daher eine veränderbare Kopie.
        var kultur = (CultureInfo)CultureInfo.GetCultureInfo("de-DE").Clone();
        kultur.DateTimeFormat.ShortDatePattern = "dd-MM-yyyy";
        kultur.DateTimeFormat.DateSeparator = "-";

        // Für den aktuellen (Oberflächen-)Thread ...
        CultureInfo.CurrentCulture = kultur;
        CultureInfo.CurrentUICulture = kultur;
        // ... und für alle Threads, die später entstehen (z. B. nach await).
        CultureInfo.DefaultThreadCurrentCulture = kultur;
        CultureInfo.DefaultThreadCurrentUICulture = kultur;
    }
}
