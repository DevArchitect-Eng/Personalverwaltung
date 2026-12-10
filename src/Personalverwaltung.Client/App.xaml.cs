using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows;
using Personalverwaltung.Client.Services;
using Personalverwaltung.Client.ViewModels;
using Personalverwaltung.Client.Views;

namespace Personalverwaltung.Client;

/// <summary>
/// Einstiegspunkt der WPF-Anwendung. Stellt beim Start die Kultur ein, liest die Basis-URL der API
/// aus appsettings.json, erzeugt damit den einen ApiClient und das MainViewModel und zeigt das
/// Hauptfenster mit diesem ViewModel als DataContext.
/// </summary>
/// <remarks>
/// Ohne DI-Container: Der ApiClient wird hier einmal erzeugt und über das MainViewModel an die
/// ViewModels der Registerkarten weitergereicht (Konstruktor-Parameter vom Typ IApiClient).
/// </remarks>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Zuerst die Kultur, damit schon das erste Fenster deutsch formatiert.
        KulturEinstellen();

        Uri apiBasisUrl;
        try
        {
            apiBasisUrl = ApiBasisUrlLesen();
        }
        catch (Exception ex) when (ex is IOException or JsonException or InvalidOperationException
                                       or KeyNotFoundException or UnauthorizedAccessException)
        {
            // Ohne Adresse der API kann das Programm nichts anzeigen: Meldung und beenden.
            MessageBox.Show(
                "Die Einstellungen konnten nicht gelesen werden:\n" + ex.Message,
                "Personalverwaltung", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
            return;
        }

        IApiClient api = new ApiClient(apiBasisUrl);

        var hauptfenster = new MainWindow
        {
            DataContext = new MainViewModel(api)
        };
        hauptfenster.Show();
    }

    /// <summary>
    /// Liest "ApiBasisUrl" aus appsettings.json im Programmordner, z. B. https://localhost:7001/.
    /// Die Datei wird einfach mit System.Text.Json gelesen; ein zusätzliches Paket wie
    /// Microsoft.Extensions.Configuration ist für einen einzelnen Wert nicht nötig.
    /// </summary>
    private static Uri ApiBasisUrlLesen()
    {
        // AppContext.BaseDirectory ist der Ordner der .exe; dorthin kopiert der Build die Datei.
        var pfad = Path.Combine(AppContext.BaseDirectory, "appsettings.json");

        using var datei = File.OpenRead(pfad);
        using var json = JsonDocument.Parse(datei);

        // GetProperty wirft KeyNotFoundException, wenn der Eintrag fehlt,
        // GetString eine InvalidOperationException, wenn er kein Text ist.
        var text = json.RootElement.GetProperty("ApiBasisUrl").GetString();

        if (!Uri.TryCreate(text, UriKind.Absolute, out var url)
            || (url.Scheme != Uri.UriSchemeHttps && url.Scheme != Uri.UriSchemeHttp))
        {
            throw new InvalidOperationException(
                $"\"ApiBasisUrl\" in {pfad} ist keine gültige Adresse (Beispiel: https://localhost:7001/).");
        }

        // Die Routen im ApiClient sind relativ ("api/mitarbeiter"). Ohne / am Ende würde
        // der letzte Teil der Basis-URL beim Zusammensetzen weggelassen.
        return url.AbsoluteUri.EndsWith('/') ? url : new Uri(url.AbsoluteUri + "/");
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
