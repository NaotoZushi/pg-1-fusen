using System.Collections.ObjectModel;
using PGFusen.Commands;
using PGFusen.Models;

namespace PGFusen.ViewModels;

/// <summary>メイン画面の状態と操作を管理する。</summary>
public sealed class MainViewModel
{
    public ObservableCollection<StickyNote> Notes { get; } = [];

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

    public MainViewModel()
    {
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
}
