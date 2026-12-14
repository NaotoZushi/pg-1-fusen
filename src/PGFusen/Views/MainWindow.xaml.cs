using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Win32;
using PGFusen.Models;
using PGFusen.Services;
using PGFusen.ViewModels;

namespace PGFusen.Views;

public partial class MainWindow : Window
{
    private readonly Dictionary<Guid, StickyWindow> _stickyWindows = [];
    private readonly MainViewModel _viewModel;
    private readonly NoteStore _noteStore = new();
    private readonly BackupService _backupService = new();
    private readonly DispatcherTimer _saveTimer;
    private readonly DispatcherTimer _backupTimer;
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
                "付箋データの読み込みエラー", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        DataContext = _viewModel;
        _viewModel.Notes.CollectionChanged += Notes_CollectionChanged;
        foreach (var note in _viewModel.Notes)
            note.PropertyChanged += Note_PropertyChanged;

        _saveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
        _saveTimer.Tick += SaveTimer_Tick;
        _backupTimer = new DispatcherTimer { Interval = TimeSpan.FromHours(1) };
        _backupTimer.Tick += BackupTimer_Tick;
        Loaded += MainWindow_Loaded;
        Closing += MainWindow_Closing;
    }

    private async void MainWindow_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers != ModifierKeys.Control)
            return;

        if (e.Key == Key.N)
        {
            _viewModel.AddNoteCommand.Execute(null);
            e.Handled = true;
        }
        else if (e.Key == Key.S)
        {
            _saveTimer.Stop();
            await SaveNotesAsync();
            e.Handled = true;
        }
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        await EnsureAutomaticBackupAsync();
        _backupTimer.Start();
    }

    private async void BackupTimer_Tick(object? sender, EventArgs e) => await EnsureAutomaticBackupAsync();

    private async Task EnsureAutomaticBackupAsync()
    {
        if (!_persistenceEnabled || _viewModel.Notes.Count == 0 || !_backupService.IsAutomaticBackupDue(TimeSpan.FromHours(24)))
            return;

        try { await _backupService.CreateAutomaticBackupAsync(_viewModel.Notes.ToList()); }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            MessageBox.Show($"自動バックアップを作成できませんでした。\n\n{exception.Message}",
                "自動バックアップエラー", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void Notes_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems is not null)
            foreach (StickyNote note in e.OldItems)
            {
                note.PropertyChanged -= Note_PropertyChanged;
                if (_stickyWindows.Remove(note.Id, out var window)) window.Close();
            }
        if (e.NewItems is not null)
            foreach (StickyNote note in e.NewItems) note.PropertyChanged += Note_PropertyChanged;
        ScheduleSave();
    }

    private void Note_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is null ||
            e.PropertyName is nameof(StickyNote.Text) or nameof(StickyNote.Color) or
                nameof(StickyNote.FrameColor) or nameof(StickyNote.FrameShape) or
                nameof(StickyNote.Left) or nameof(StickyNote.Top) or
                nameof(StickyNote.Width) or nameof(StickyNote.Height) or
                nameof(StickyNote.IsAlwaysOnTop))
            ScheduleSave();
    }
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
        try { await _noteStore.SaveAsync(_viewModel.Notes.ToList()); }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            _saveTimer.Stop();
            MessageBox.Show($"付箋を保存できませんでした。\n\n{exception.Message}",
                "自動保存エラー", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void Backup_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog {
            Title = "付箋のバックアップ先を選択",
            Filter = "PG Fusen バックアップ (*.json)|*.json",
            FileName = $"PGFusen-{DateTime.Now:yyyyMMdd-HHmmss}.json",
            AddExtension = true, DefaultExt = ".json"
        };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            await _backupService.SaveBackupAsync(dialog.FileName, _viewModel.Notes.ToList());
            MessageBox.Show("バックアップを保存しました。", "バックアップ完了", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            MessageBox.Show($"バックアップに失敗しました。\n\n{exception.Message}", "バックアップエラー", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void Restore_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Title = "復元するバックアップを選択",
            Filter = "PG Fusen バックアップ (*.json)|*.json", CheckFileExists = true, Multiselect = false };
        if (dialog.ShowDialog(this) != true) return;
        if (MessageBox.Show("現在の付箋をバックアップした後、選択したファイルの内容に置き換えます。\n続行しますか？",
            "バックアップから復元", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        try
        {
            var restoredNotes = _backupService.LoadBackup(dialog.FileName);
            if (_viewModel.Notes.Count > 0)
                await _backupService.CreateAutomaticBackupAsync(_viewModel.Notes.ToList());
            _viewModel.Notes.Clear();
            foreach (var note in restoredNotes) _viewModel.Notes.Add(note);
            await SaveNotesAsync();
            MessageBox.Show($"{restoredNotes.Count} 件の付箋を復元しました。", "復元完了", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Text.Json.JsonException or InvalidDataException)
        {
            MessageBox.Show($"復元できませんでした。現在の付箋は変更していません。\n\n{exception.Message}",
                "復元エラー", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void OpenSticky_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: StickyNote note }) return;
        if (_stickyWindows.TryGetValue(note.Id, out var existing)) { existing.Activate(); return; }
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
        _backupTimer.Stop();
        await SaveNotesAsync();
        e.Cancel = false;
        Close();
    }

    protected override void OnClosed(EventArgs e)
    {
        _viewModel.Notes.CollectionChanged -= Notes_CollectionChanged;
        foreach (var note in _viewModel.Notes) note.PropertyChanged -= Note_PropertyChanged;
        foreach (var window in _stickyWindows.Values.ToArray()) window.Close();
        _stickyWindows.Clear();
        base.OnClosed(e);
    }
}