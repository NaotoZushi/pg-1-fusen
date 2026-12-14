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
        Assert.Same(note, Assert.Single(viewModel.DisplayedNotes));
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
        Assert.Empty(viewModel.DisplayedNotes);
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
    public void SearchText_FiltersMatchesButDisplaysAllNotesByDefault()
    {
        var viewModel = CreateNotes();

        viewModel.SearchText = "meeting";

        Assert.Equal(3, viewModel.TotalCount);
        Assert.Equal(1, viewModel.ResultCount);
        Assert.Equal("Team meeting at 10", Assert.Single(viewModel.FilteredNotes).Text);
        Assert.Equal(3, viewModel.DisplayedNotes.Count);
        Assert.Equal(new[] { false, true, false }, viewModel.Notes.Select(note => note.IsSearchMatch));
    }

    [Fact]
    public void ShowMatchesOnly_DisplaysOnlyMatchingNotesWhenEnabled()
    {
        var viewModel = CreateNotes();
        viewModel.SearchText = "meeting";

        viewModel.ShowMatchesOnly = true;

        Assert.Same(viewModel.FilteredNotes[0], Assert.Single(viewModel.DisplayedNotes));
        Assert.Equal("Team meeting at 10", viewModel.DisplayedNotes[0].Text);
        Assert.Equal(3, viewModel.Notes.Count);
    }

    [Fact]
    public void ShowMatchesOnly_DisplaysAllNotesWhenSearchIsEmpty()
    {
        var viewModel = CreateNotes();
        viewModel.ShowMatchesOnly = true;

        Assert.Equal(3, viewModel.DisplayedNotes.Count);

        viewModel.SearchText = "meeting";
        Assert.Single(viewModel.DisplayedNotes);

        viewModel.SearchText = string.Empty;
        Assert.Equal(3, viewModel.DisplayedNotes.Count);
    }

    [Fact]
    public void ShowMatchesOnly_CanBeTurnedOffWithoutChangingSearchMatches()
    {
        var viewModel = CreateNotes();
        viewModel.SearchText = "meeting";
        viewModel.ShowMatchesOnly = true;
        viewModel.ShowMatchesOnly = false;

        Assert.Equal(3, viewModel.DisplayedNotes.Count);
        Assert.Single(viewModel.FilteredNotes);
        Assert.Equal(new[] { false, true, false }, viewModel.Notes.Select(note => note.IsSearchMatch));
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
        Assert.Equal(4, viewModel.DisplayedNotes.Count);
    }

    [Fact]
    public void SearchText_EmptyOrWhitespaceShowsAllNotesAndClearsMatchFlags()
    {
        var viewModel = CreateNotes();
        viewModel.SearchText = "meeting";
        viewModel.SearchText = "   ";

        Assert.Equal(3, viewModel.ResultCount);
        Assert.Equal(3, viewModel.FilteredNotes.Count);
        Assert.All(viewModel.Notes, note => Assert.False(note.IsSearchMatch));
    }

    [Fact]
    public void EditingNoteText_RefreshesSearchResultsAndMatchFlagImmediately()
    {
        var viewModel = CreateNotes();
        viewModel.SearchText = "urgent";

        var note = viewModel.Notes[0];
        Assert.False(note.IsSearchMatch);

        note.Text = "Urgent: call the client";

        Assert.True(note.IsSearchMatch);
        Assert.Single(viewModel.FilteredNotes);
        Assert.Equal(3, viewModel.DisplayedNotes.Count);
    }

    [Fact]
    public void AddingAndDeletingNotes_RespectsActiveSearchAndDisplayOption()
    {
        var viewModel = CreateNotes();
        viewModel.SearchText = "new";
        viewModel.ShowMatchesOnly = true;

        var added = new StickyNote { Text = "New note" };
        viewModel.Notes.Add(added);
        Assert.Same(added, Assert.Single(viewModel.DisplayedNotes));

        viewModel.Notes.Remove(added);
        Assert.Empty(viewModel.DisplayedNotes);
        Assert.Equal(3, viewModel.TotalCount);
    }

    [Fact]
    public void ClearingNotes_LeavesNoStaleSearchResults()
    {
        var viewModel = CreateNotes();
        viewModel.SearchText = "project";

        viewModel.Notes.Clear();

        Assert.Empty(viewModel.FilteredNotes);
        Assert.Empty(viewModel.DisplayedNotes);
        Assert.Equal(0, viewModel.TotalCount);
    }

    [Fact]
    public void SearchMatchFlag_IsNotSerialized()
    {
        var note = new StickyNote { Text = "match", IsSearchMatch = true };

        var json = System.Text.Json.JsonSerializer.Serialize(note);

        Assert.DoesNotContain("IsSearchMatch", json);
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
