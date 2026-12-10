using System.Windows.Input;

namespace Personalverwaltung.Client.Commands;

/// <summary>
/// Einfacher Befehl für Buttons im MVVM-Muster. Statt eines Click-Ereignisses im Code-Behind
/// bindet der Button an einen Befehl im ViewModel (<c>Command="{Binding SpeichernCommand}"</c>).
/// Der RelayCommand „reicht“ den Klick an eine Methode des ViewModels weiter.
///
/// Asynchrone API-Aufrufe werden als <c>async</c>-Lambda übergeben, z. B.
/// <c>new RelayCommand(async _ => await LadenAsync())</c>. Fehler fängt dann das ViewModel
/// selbst mit try/catch ab; einen eigenen AsyncRelayCommand gibt es bewusst nicht.
/// </summary>
public class RelayCommand : ICommand
{
    // Was beim Klick passieren soll.
    private readonly Action<object?> _execute;

    // Ob der Befehl gerade erlaubt ist. null heißt: immer erlaubt.
    private readonly Func<object?, bool>? _canExecute;

    /// <summary>
    /// Erstellt den Befehl.
    /// </summary>
    /// <param name="execute">Methode, die beim Ausführen aufgerufen wird.</param>
    /// <param name="canExecute">Optionale Bedingung; liefert sie false, ist der Button deaktiviert.</param>
    public RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null)
    {
        _execute = execute ?? throw new ArgumentNullException(nameof(execute));
        _canExecute = canExecute;
    }

    /// <summary>
    /// WPF fragt über dieses Ereignis neu nach <see cref="CanExecute"/>. Wir hängen es an
    /// CommandManager.RequerySuggested: WPF löst das von selbst aus, z. B. nach Tastatur- oder
    /// Mauseingaben. So aktivieren und deaktivieren sich Buttons automatisch, ohne dass jedes
    /// ViewModel das selbst melden muss.
    /// </summary>
    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    /// <summary>
    /// Wird von WPF aufgerufen, um zu entscheiden, ob der gebundene Button aktiv ist.
    /// </summary>
    /// <param name="parameter">Wert aus CommandParameter im XAML (meist null).</param>
    public bool CanExecute(object? parameter)
    {
        return _canExecute == null || _canExecute(parameter);
    }

    /// <summary>
    /// Wird von WPF beim Klick aufgerufen und führt die übergebene Methode aus.
    /// </summary>
    /// <param name="parameter">Wert aus CommandParameter im XAML (meist null).</param>
    public void Execute(object? parameter)
    {
        _execute(parameter);
    }
}
