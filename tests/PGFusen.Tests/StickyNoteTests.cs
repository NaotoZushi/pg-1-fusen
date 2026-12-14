using Xunit;
using PGFusen.Models;

namespace PGFusen.Tests;

public sealed class StickyNoteTests
{
    [Fact]
    public void NewNote_HasUniqueIdAndDefaultSize()
    {
        var first = new StickyNote();
        var second = new StickyNote();

        Assert.NotEqual(first.Id, second.Id);
        Assert.Equal(260, first.Width);
        Assert.Equal(220, first.Height);
    }

    [Theory]
    [InlineData(100, 180)]
    [InlineData(180, 180)]
    [InlineData(500, 500)]
    public void Width_IsClampedToMinimum(double requested, double expected)
    {
        var note = new StickyNote { Width = requested };
        Assert.Equal(expected, note.Width);
    }

    [Theory]
    [InlineData(50, 140)]
    [InlineData(140, 140)]
    [InlineData(400, 400)]
    public void Height_IsClampedToMinimum(double requested, double expected)
    {
        var note = new StickyNote { Height = requested };
        Assert.Equal(expected, note.Height);
    }

    [Fact]
    public void Text_PreservesJapaneseAndLineBreaks()
    {
        var note = new StickyNote { Text = "日本語のメモ\n2行目" };
        Assert.Equal("日本語のメモ\n2行目", note.Text);
    }

    [Fact]
    public void Color_CanBeChanged()
    {
        var note = new StickyNote { Color = "#FFD6D6" };
        Assert.Equal("#FFD6D6", note.Color);
    }
}
