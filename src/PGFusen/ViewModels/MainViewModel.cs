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
    private bool _showMatchesOnly;
    private StickyNote? _selectedSearchResult;

    public ObservableCollection<StickyNote> Notes { get; } = [];
    public ObservableCollection<StickyNote> FilteredNotes { get; } = [];
    public ObservableCollection<StickyNote> DisplayedNotes { get; } = [];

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

    /// <summary>検索条件が入力されているかどうか。</summary>
    public bool IsSearchActive => !string.IsNullOrWhiteSpace(SearchText);

    /// <summary>検索に一致した付箋だけを一覧に表示するかどうか。</summary>
    public bool ShowMatchesOnly
    {
        get => _showMatchesOnly;
        set
        {
            if (_showMatchesOnly == value) return;
            _showMatchesOnly = value;
            OnPropertyChanged();
            RefreshDisplayedNotes();
        }
    }

    /// <summary>現在選択中の検索結果。</summary>
    public StickyNote? SelectedSearchResult
    {
        get => _selectedSearchResult;
        private set
        {
            if (ReferenceEquals(_selectedSearchResult, value)) return;
            if (_selectedSearchResult is not null)
                _selectedSearchResult.IsSearchSelected = false;
            _selectedSearchResult = value;
            if (_selectedSearchResult is not null)
                _selectedSearchResult.IsSearchSelected = true;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CurrentSearchResultPosition));
        }
    }

    /// <summary>検索結果内の現在位置（1始まり、未選択時は0）。</summary>
    public int CurrentSearchResultPosition =>
        SelectedSearchResult is null ? 0 : FilteredNotes.IndexOf(SelectedSearchResult) + 1;

    /// <summary>選択可能な付箋色。</summary>
    public IReadOnlyList<string> AvailableColors { get; } =
    [
        "#FFF9A6", "#FFD6D6", "#CFF2D8", "#CFE8FF", "#E8D8FF", "#FFE4C2"
    ];

    /// <summary>外枠に使用できる色。</summary>
    public IReadOnlyList<string> AvailableFrameColors { get; } =
    [
        "#374151", "#FFFFFF", "#EF4444", "#F97316", "#EAB308",
        "#22C55E", "#06B6D4", "#3B82F6", "#8B5CF6", "#EC4899"
    ];

    /// <summary>選択可能な外枠形状。</summary>
    public IReadOnlyList<string> AvailableFrameShapes { get; } =
    [
        "角丸", "角型", "丸型"
    ];

    public RelayCommand AddNoteCommand { get; }
    public RelayCommand DeleteNoteCommand { get; }
    public RelayCommand PreviousSearchResultCommand { get; }
    public RelayCommand NextSearchResultCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;

    public MainViewModel()
    {
        Notes.CollectionChanged += Notes_CollectionChanged;
        AddNoteCommand = new RelayCommand(AddNote);
        DeleteNoteCommand = new RelayCommand(
            parameter => { if (parameter is StickyNote note) Notes.Remove(note); },
            parameter => parameter is StickyNote note && Notes.Contains(note));
        PreviousSearchResultCommand = new RelayCommand(
            () => MoveSearchSelection(-1), () => IsSearchActive && ResultCount > 0);
        NextSearchResultCommand = new RelayCommand(
            () => MoveSearchSelection(1), () => IsSearchActive && ResultCount > 0);
    }

    private void AddNote()
    {
        var offset = (Notes.Count % 8) * 28;
        Notes.Add(new StickyNote { Text = "新しい付箋", Left = 120 + offset, Top = 120 + offset });
    }

    private void Notes_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Reset)
        {
            foreach (var note in _subscribedNotes)
            {
                note.PropertyChanged -= Note_PropertyChanged;
                note.IsSearchMatch = false;
                note.IsSearchSelected = false;
            }
            _subscribedNotes.Clear();
        }
        else if (e.OldItems is not null)
        {
            foreach (StickyNote note in e.OldItems)
            {
                note.IsSearchMatch = false;
                note.IsSearchSelected = false;
                Unsubscribe(note);
            }
        }

        if (e.NewItems is not null)
            foreach (StickyNote note in e.NewItems) Subscribe(note);

        RefreshFilteredNotes();
        OnPropertyChanged(nameof(Notes));
        OnPropertyChanged(nameof(TotalCount));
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
        var previousSelectionId = SelectedSearchResult?.Id;
        var keyword = SearchText.Trim();
        var matches = new List<StickyNote>();

        foreach (var note in Notes)
        {
            var isMatch = !string.IsNullOrEmpty(keyword)
                && note.Text.Contains(keyword, StringComparison.CurrentCultureIgnoreCase);
            note.IsSearchMatch = isMatch;
            if (string.IsNullOrEmpty(keyword) || isMatch)
                matches.Add(note);
        }

        FilteredNotes.Clear();
        foreach (var note in matches)
            FilteredNotes.Add(note);

        var nextSelection = !string.IsNullOrEmpty(keyword)
            ? matches.FirstOrDefault(note => note.Id == previousSelectionId) ?? matches.FirstOrDefault()
            : null;
        SelectedSearchResult = nextSelection;

        RefreshDisplayedNotes();
        OnPropertyChanged(nameof(FilteredNotes));
        OnPropertyChanged(nameof(ResultCount));
        OnPropertyChanged(nameof(TotalCount));
        OnPropertyChanged(nameof(CurrentSearchResultPosition));
        PreviousSearchResultCommand.RaiseCanExecuteChanged();
        NextSearchResultCommand.RaiseCanExecuteChanged();
    }

    private void MoveSearchSelection(int direction)
    {
        if (!IsSearchActive || FilteredNotes.Count == 0) return;
        var currentIndex = SelectedSearchResult is null ? -1 : FilteredNotes.IndexOf(SelectedSearchResult);
        var nextIndex = currentIndex < 0
            ? (direction > 0 ? 0 : FilteredNotes.Count - 1)
            : (currentIndex + direction + FilteredNotes.Count) % FilteredNotes.Count;
        SelectedSearchResult = FilteredNotes[nextIndex];
    }

    private void RefreshDisplayedNotes()
    {
        var source = ShowMatchesOnly && IsSearchActive ? FilteredNotes : Notes;
        DisplayedNotes.Clear();
        foreach (var note in source)
            DisplayedNotes.Add(note);
        OnPropertyChanged(nameof(DisplayedNotes));
    }

    /// <summary>検索語に一致する付箋の件数。</summary>
    public int ResultCount => FilteredNotes.Count;

    /// <summary>登録されている付箋の総件数。</summary>
    public int TotalCount => Notes.Count;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
