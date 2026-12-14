using PGFusen.Models;
using PGFusen.ViewModels;
using Xunit;

namespace PGFusen.Tests;

public sealed class MainViewModelTests
{
    [Fact]
    public void AddNoteCommand_AddsNote()
    {
        var viewModel = new MainViewModel();

        viewModel.AddNoteCommand.Execute(null);

        var note = Assert.Single(viewModel.Notes);
        Assert.Equal("新しい付箋", note.Text);
        Assert.Same(note, Assert.Single(viewModel.FilteredNotes));
    }

    [Fact]
    public void DeleteNoteCommand_RemovesSelectedNote()
    {
        var viewModel = new MainViewModel();
        viewModel.AddNoteCommand.Execute(null);
        var note = Assert.Single(viewModel.Notes);

        Assert.True(viewModel.DeleteNoteCommand.CanExecute(note));
        viewModel.DeleteNoteCommand.Execute(note);

        Assert.Empty(viewModel.Notes);
        Assert.Empty(viewModel.FilteredNotes);
        Assert.False(viewModel.DeleteNoteCommand.CanExecute(note));
    }

    [Fact]
    public void DeleteNoteCommand_IgnoresNonNoteParameter()
    {
        var viewModel = new MainViewModel();
        viewModel.AddNoteCommand.Execute(null);

        Assert.False(viewModel.DeleteNoteCommand.CanExecute("invalid"));
        viewModel.DeleteNoteCommand.Execute("invalid");

        Assert.Single(viewModel.Notes);
    }

    [Fact]
    public void SearchText_FiltersNotesWithoutRemovingOriginalNotes()
    {
        var viewModel = CreateNotes();

        viewModel.SearchText = "meeting";

        Assert.Equal(3, viewModel.TotalCount);
        Assert.Equal(1, viewModel.ResultCount);
        Assert.Equal("Team meeting at 10", Assert.Single(viewModel.FilteredNotes).Text);
    }

    [Fact]
    public void SearchText_IsCaseInsensitiveAndTrimsWhitespace()
    {
        var viewModel = CreateNotes();

        viewModel.SearchText = "  PROJECT  ";

        Assert.Equal("Project deadline", Assert.Single(viewModel.FilteredNotes).Text);
    }

    [Fact]
    public void SearchText_MatchesJapaneseText()
    {
        var viewModel = CreateNotes();
        viewModel.Notes.Add(new StickyNote { Text = "明日の会議資料を準備する" });

        viewModel.SearchText = "会議資料";

        Assert.Equal("明日の会議資料を準備する", Assert.Single(viewModel.FilteredNotes).Text);
        Assert.Equal(4, viewModel.TotalCount);
    }

    [Fact]
    public void SearchText_EmptyOrWhitespaceShowsAllNotes()
    {
        var viewModel = CreateNotes();
        viewModel.SearchText = "meeting";
        viewModel.SearchText = "   ";

        Assert.Equal(3, viewModel.ResultCount);
        Assert.Equal(3, viewModel.FilteredNotes.Count);
    }

    [Fact]
    public void SearchText_ActivatesGlowOnlyWhileSearchTextIsPresent()
    {
        var viewModel = CreateNotes();

        Assert.False(viewModel.IsSearchActive);

        viewModel.SearchText = "meeting";
        Assert.True(viewModel.IsSearchActive);

        viewModel.SearchText = "   ";
        Assert.False(viewModel.IsSearchActive);
    }

    [Fact]
    public void EditingNoteText_RefreshesSearchResultsImmediately()
    {
        var viewModel = CreateNotes();
        viewModel.SearchText = "urgent";

        var note = viewModel.Notes[0];
        Assert.Empty(viewModel.FilteredNotes);

        note.Text = "Urgent: call the client";

        Assert.Same(note, Assert.Single(viewModel.FilteredNotes));
    }

    [Fact]
    public void AddingAndDeletingNotes_RespectsActiveSearch()
    {
        var viewModel = CreateNotes();
        viewModel.SearchText = "new";

        viewModel.Notes.Add(new StickyNote { Text = "New note" });
        Assert.Single(viewModel.FilteredNotes);

        viewModel.Notes.Remove(viewModel.Notes[^1]);
        Assert.Empty(viewModel.FilteredNotes);
        Assert.Equal(3, viewModel.TotalCount);
    }

    [Fact]
    public void ClearingNotes_LeavesNoStaleSearchResults()
    {
        var viewModel = CreateNotes();
        viewModel.SearchText = "project";

        viewModel.Notes.Clear();

        Assert.Empty(viewModel.FilteredNotes);
        Assert.Equal(0, viewModel.TotalCount);
    }

    private static MainViewModel CreateNotes()
    {
        var viewModel = new MainViewModel();
        viewModel.Notes.Add(new StickyNote { Text = "Shopping list" });
        viewModel.Notes.Add(new StickyNote { Text = "Team meeting at 10" });
        viewModel.Notes.Add(new StickyNote { Text = "Project deadline" });
        return viewModel;
    }
}
