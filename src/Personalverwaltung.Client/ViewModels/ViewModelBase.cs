using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Personalverwaltung.Client.ViewModels;

/// <summary>
/// Basisklasse für alle ViewModels. Sie meldet der Oberfläche, wenn sich eine Eigenschaft
/// geändert hat, damit die gebundenen Steuerelemente (Data Binding) den neuen Wert anzeigen.
/// Abstrakt, weil es kein ViewModel „an sich“ gibt, nur konkrete wie MitarbeiterViewModel.
/// </summary>
public abstract class ViewModelBase : INotifyPropertyChanged
{
    /// <summary>
    /// Auf dieses Ereignis hört WPF bei jedem Binding. Wird es ausgelöst, liest die
    /// Oberfläche die genannte Eigenschaft neu aus.
    /// </summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Meldet der Oberfläche, dass sich eine Eigenschaft geändert hat. Wird direkt gebraucht
    /// für berechnete Eigenschaften, die kein eigenes Feld haben (z. B. „IstBearbeitbar“).
    /// [CallerMemberName] setzt den Namen der aufrufenden Eigenschaft automatisch ein,
    /// so gibt es keine Tippfehler in Eigenschaftsnamen als Text.
    /// </summary>
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    /// <summary>
    /// Setzt das Feld einer Eigenschaft und meldet die Änderung – aber nur, wenn sich der Wert
    /// wirklich geändert hat. Das spart unnötige Aktualisierungen der Oberfläche.
    /// Verwendung im Setter: <c>set => SetProperty(ref _suchtext, value);</c>
    /// </summary>
    /// <returns>true, wenn der Wert geändert wurde; sonst false.</returns>
    protected bool SetProperty<T>(ref T feld, T wert, [CallerMemberName] string? name = null)
    {
        // Gleicher Wert wie vorher: nichts tun, nichts melden.
        if (EqualityComparer<T>.Default.Equals(feld, wert))
        {
            return false;
        }

        feld = wert;
        OnPropertyChanged(name);
        return true;
    }
}
