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
}
