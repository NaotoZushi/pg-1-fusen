using PGFusen.Models;
using PGFusen.Services;
using Xunit;

namespace PGFusen.Tests;

public sealed class NoteStoreTests
{
    [Fact]
    public async Task SaveAndLoad_PreservesNoteProperties()
    {
        var directory = Path.Combine(Path.GetTempPath(), "PGFusenTests", Guid.NewGuid().ToString("N"));
        var path = Path.Combine(directory, "notes.json");
        var store = new NoteStore(path);
        var note = new StickyNote
        {
            Text = "保存テスト\n2行目",
            Color = "#FFD6D6",
            Left = 345,
            Top = 456,
            Width = 420,
            Height = 310,
            IsAlwaysOnTop = true
        };

        try
        {
            await store.SaveAsync([note]);
            var loaded = Assert.Single(store.Load());

            Assert.Equal(note.Id, loaded.Id);
            Assert.Equal(note.Text, loaded.Text);
            Assert.Equal(note.Color, loaded.Color);
            Assert.Equal(note.Left, loaded.Left);
            Assert.Equal(note.Top, loaded.Top);
            Assert.Equal(note.Width, loaded.Width);
            Assert.Equal(note.Height, loaded.Height);
            Assert.True(loaded.IsAlwaysOnTop);
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, true);
        }
    }

    [Fact]
    public void Load_WhenJsonIsCorrupt_ThrowsAndKeepsOriginalFile()
    {
        var directory = Path.Combine(Path.GetTempPath(), "PGFusenTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "notes.json");
        const string invalidJson = "{ invalid json";
        File.WriteAllText(path, invalidJson);

        try
        {
            var store = new NoteStore(path);
            Assert.Throws<System.Text.Json.JsonException>(() => store.Load());
            Assert.Equal(invalidJson, File.ReadAllText(path));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task SaveAsync_WhenEmptyCollection_LoadsAsEmpty()
    {
        var directory = Path.Combine(Path.GetTempPath(), "PGFusenTests", Guid.NewGuid().ToString("N"));
        var store = new NoteStore(Path.Combine(directory, "notes.json"));

        try
        {
            await store.SaveAsync([]);
            Assert.Empty(store.Load());
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, true);
        }
    }
}
