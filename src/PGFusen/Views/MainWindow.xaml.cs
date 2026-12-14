using System.Collections.Specialized;
using System.Windows;
using PGFusen.Models;
using PGFusen.ViewModels;

namespace PGFusen.Views;

public partial class MainWindow : Window
{
    private readonly Dictionary<Guid, StickyWindow> _stickyWindows = [];
    private readonly MainViewModel _viewModel;

    public MainWindow()
    {
        InitializeComponent();
        _viewModel = new MainViewModel();
        DataContext = _viewModel;
        _viewModel.Notes.CollectionChanged += Notes_CollectionChanged;
    }

    private void Notes_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action != NotifyCollectionChangedAction.Remove || e.OldItems is null) return;

        foreach (StickyNote note in e.OldItems)
        {
            if (_stickyWindows.Remove(note.Id, out var window))
                window.Close();
        }
    }

    private void OpenSticky_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: StickyNote note }) return;
        if (_stickyWindows.TryGetValue(note.Id, out var existing))
        {
            existing.Activate();
            return;
        }

        var window = new StickyWindow(note);
        _stickyWindows[note.Id] = window;
        window.Closed += (_, _) => _stickyWindows.Remove(note.Id);
        window.Show();
    }

    protected override void OnClosed(EventArgs e)
    {
        _viewModel.Notes.CollectionChanged -= Notes_CollectionChanged;
        foreach (var window in _stickyWindows.Values.ToArray())
            window.Close();
        _stickyWindows.Clear();
        base.OnClosed(e);
    }
}
