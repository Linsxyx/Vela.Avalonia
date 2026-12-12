using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

namespace Vela.Avalonia.Primitives;

/// <summary>
/// Observable collection supporting single-notification batch replacement (<see cref="ReplaceAll"/>)
/// to avoid per-item layout thrashing in virtualized lists and searchable selectors.
/// </summary>
public sealed class VelaObservableList<T> : ObservableCollection<T>
{
    public void ReplaceAll(IEnumerable<T> items)
    {
        CheckReentrancy();
        Items.Clear();
        foreach (var item in items)
            Items.Add(item);

        OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
        OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }
}
