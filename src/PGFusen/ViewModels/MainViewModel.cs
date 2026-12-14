using System.Collections.ObjectModel;
using PGFusen.Commands;
using PGFusen.Models;

namespace PGFusen.ViewModels;

/// <summary>メイン画面の状態と操作を管理する。</summary>
public sealed class MainViewModel
{
    public ObservableCollection<StickyNote> Notes { get; } = [];
    public RelayCommand AddNoteCommand { get; }

    public MainViewModel()
    {
        AddNoteCommand = new RelayCommand(AddNote);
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
