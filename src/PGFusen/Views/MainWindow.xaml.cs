using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using PGFusen.Models;
using PGFusen.Services;
using PGFusen.ViewModels;

namespace PGFusen.Views;

public partial class MainWindow : Window
{
    private readonly Dictionary<Guid, StickyWindow> _stickyWindows = [];
    private readonly MainViewModel _viewModel;
    private readonly NoteStore _noteStore = new();
    private readonly DispatcherTimer _saveTimer;
    private bool _persistenceEnabled = true;
    private bool _isClosing;

    public MainWindow()
    {
        InitializeComponent();
        _viewModel = new MainViewModel();

        try
        {
            foreach (var note in _noteStore.Load())
                _viewModel.Notes.Add(note);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Text.Json.JsonException or InvalidDataException)
        {
            _persistenceEnabled = false;
            MessageBox.Show(
                $"保存済みデータを読み込めませんでした。元のファイルは上書きしません。\n\n{exception.Message}\n\n保存先: {_noteStore.FilePath}",
                "付箋データの読み込みエラー",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }

        DataContext = _viewModel;
        _viewModel.Notes.CollectionChanged += Notes_CollectionChanged;
        foreach (var note in _viewModel.Notes)
            note.PropertyChanged += Note_PropertyChanged;

        _saveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
        _saveTimer.Tick += SaveTimer_Tick;
        Closing += MainWindow_Closing;
    }

    private void Notes_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems is not null)
        {
            foreach (StickyNote note in e.OldItems)
            {
                note.PropertyChanged -= Note_PropertyChanged;
                if (_stickyWindows.Remove(note.Id, out var window))
                    window.Close();
            }
        }

        if (e.NewItems is not null)
        {
            foreach (StickyNote note in e.NewItems)
                note.PropertyChanged += Note_PropertyChanged;
        }

        ScheduleSave();
    }

    private void Note_PropertyChanged(object? sender, PropertyChangedEventArgs e) => ScheduleSave();

    private void ScheduleSave()
    {
        if (!_persistenceEnabled || _isClosing) return;
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    private async void SaveTimer_Tick(object? sender, EventArgs e)
    {
        _saveTimer.Stop();
        await SaveNotesAsync();
    }

    private async Task SaveNotesAsync()
    {
        if (!_persistenceEnabled) return;
        try
        {
            await _noteStore.SaveAsync(_viewModel.Notes.ToList());
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            _saveTimer.Stop();
            MessageBox.Show(
                $"付箋を保存できませんでした。\n\n{exception.Message}",
                "自動保存エラー",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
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

    private async void MainWindow_Closing(object? sender, CancelEventArgs e)
    {
        if (_isClosing) return;
        e.Cancel = true;
        _isClosing = true;
        _saveTimer.Stop();

        await SaveNotesAsync();

        e.Cancel = false;
        Close();
    }

    protected override void OnClosed(EventArgs e)
    {
        _viewModel.Notes.CollectionChanged -= Notes_CollectionChanged;
        foreach (var note in _viewModel.Notes)
            note.PropertyChanged -= Note_PropertyChanged;

        foreach (var window in _stickyWindows.Values.ToArray())
            window.Close();
        _stickyWindows.Clear();
        base.OnClosed(e);
    }
}
