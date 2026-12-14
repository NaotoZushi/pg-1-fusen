using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using PGFusen.Commands;
using PGFusen.Models;

namespace PGFusen.ViewModels;

/// <summary>メイン画面の付箋一覧、検索状態、操作を管理する。</summary>
public sealed class MainViewModel : INotifyPropertyChanged
{
    private readonly HashSet<StickyNote> _subscribedNotes = [];
    private string _searchText = string.Empty;

    public ObservableCollection<StickyNote> Notes { get; } = [];
    public ObservableCollection<StickyNote> FilteredNotes { get; } = [];

    /// <summary>本文検索に使用するキーワード。</summary>
    public string SearchText
    {
        get => _searchText;
        set
        {
            if (_searchText == value) return;
            _searchText = value ?? string.Empty;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsSearchActive));
            RefreshFilteredNotes();
        }
    }

    /// <summary>検索条件が入力され、検索結果表示中かどうか。</summary>
    public bool IsSearchActive => !string.IsNullOrWhiteSpace(SearchText);

    /// <summary>選択可能な付箋色。</summary>
    public IReadOnlyList<string> AvailableColors { get; } =
    [
        "#FFF9A6", // yellow
        "#FFD6D6", // pink
        "#CFF2D8", // green
        "#CFE8FF", // blue
        "#E8D8FF", // purple
        "#FFE4C2"  // orange
    ];

    public RelayCommand AddNoteCommand { get; }
    public RelayCommand DeleteNoteCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;

    public MainViewModel()
    {
        Notes.CollectionChanged += Notes_CollectionChanged;
        AddNoteCommand = new RelayCommand(AddNote);
        DeleteNoteCommand = new RelayCommand(
            parameter =>
            {
                if (parameter is StickyNote note)
                    Notes.Remove(note);
            },
            parameter => parameter is StickyNote note && Notes.Contains(note));
    }

    private void AddNote()
    {
        var offset = (Notes.Count % 8) * 28;
        Notes.Add(new StickyNote
        {
            Text = "新しい付箋",
            Left = 120 + offset,
            Top = 120 + offset
        });
    }

    private void Notes_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Reset)
        {
            foreach (var note in _subscribedNotes)
                note.PropertyChanged -= Note_PropertyChanged;
            _subscribedNotes.Clear();
        }
        else if (e.OldItems is not null)
        {
            foreach (StickyNote note in e.OldItems)
                Unsubscribe(note);
        }

        if (e.NewItems is not null)
        {
            foreach (StickyNote note in e.NewItems)
                Subscribe(note);
        }

        RefreshFilteredNotes();
        OnPropertyChanged(nameof(Notes));
    }

    private void Subscribe(StickyNote note)
    {
        if (_subscribedNotes.Add(note))
            note.PropertyChanged += Note_PropertyChanged;
    }

    private void Unsubscribe(StickyNote note)
    {
        if (_subscribedNotes.Remove(note))
            note.PropertyChanged -= Note_PropertyChanged;
    }

    private void Note_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(StickyNote.Text) or null)
            RefreshFilteredNotes();
    }

    private void RefreshFilteredNotes()
    {
        var keyword = SearchText.Trim();
        var matches = string.IsNullOrEmpty(keyword)
            ? Notes.ToList()
            : Notes.Where(note => note.Text.Contains(keyword, StringComparison.CurrentCultureIgnoreCase)).ToList();

        FilteredNotes.Clear();
        foreach (var note in matches)
            FilteredNotes.Add(note);

        OnPropertyChanged(nameof(FilteredNotes));
        OnPropertyChanged(nameof(ResultCount));
        OnPropertyChanged(nameof(TotalCount));
    }

    /// <summary>検索条件に一致した付箋の件数。</summary>
    public int ResultCount => FilteredNotes.Count;

    /// <summary>登録されている付箋の総件数。</summary>
    public int TotalCount => Notes.Count;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
