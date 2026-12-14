using System.Windows;
using PGFusen.Models;
using PGFusen.ViewModels;

namespace PGFusen.Views;

public partial class MainWindow : Window
{
    private readonly Dictionary<Guid, StickyWindow> _stickyWindows = [];

    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainViewModel();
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
}
