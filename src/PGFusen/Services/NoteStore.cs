using System.IO;
using System.Text.Json;
using PGFusen.Models;

namespace PGFusen.Services;

/// <summary>付箋データをバージョン付きJSONファイルに保存する。</summary>
public sealed class NoteStore
{
    private const int CurrentSchemaVersion = 1;
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string _filePath;
    private readonly SemaphoreSlim _saveLock = new(1, 1);

    public NoteStore(string? filePath = null)
    {
        _filePath = filePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "PGFusen",
            "notes.json");
    }

    public string FilePath => _filePath;

    /// <summary>保存済み付箋を読み込む。破損データは上書きせず例外を返す。</summary>
    public IReadOnlyList<StickyNote> Load()
    {
        if (!File.Exists(_filePath))
            return [];

        var json = File.ReadAllText(_filePath);
        var document = JsonSerializer.Deserialize<NoteDocument>(json, JsonOptions)
            ?? throw new InvalidDataException("保存データが空か、JSON形式が正しくありません。");

        if (document.SchemaVersion != CurrentSchemaVersion)
            throw new InvalidDataException($"未対応の保存データ形式です (version: {document.SchemaVersion})。");

        var notes = document.Notes ?? throw new InvalidDataException("付箋データがありません。");
        if (notes.Any(note => note is null))
            throw new InvalidDataException("保存データに無効な付箋が含まれています。");

        var validNotes = notes.Cast<StickyNote>().ToList();
        if (validNotes.Any(note => note.Id == Guid.Empty) ||
            validNotes.Select(note => note.Id).Distinct().Count() != validNotes.Count)
            throw new InvalidDataException("付箋IDが空、または重複しています。");

        foreach (var note in validNotes)
        {
            note.Width = double.IsFinite(note.Width) ? Math.Clamp(note.Width, 180, 2000) : 260;
            note.Height = double.IsFinite(note.Height) ? Math.Clamp(note.Height, 140, 2000) : 220;
            note.Left = double.IsFinite(note.Left) ? Math.Clamp(note.Left, -10000, 10000) : 120;
            note.Top = double.IsFinite(note.Top) ? Math.Clamp(note.Top, -10000, 10000) : 120;
            if (!IsHexColor(note.Color))
                note.Color = "#FFF9A6";
            if (!IsHexColor(note.FrameColor))
                note.FrameColor = "#374151";
            note.Text ??= string.Empty;
        }

        return validNotes;
    }

    /// <summary>付箋一覧を一時ファイル経由で安全に保存する。</summary>
    public async Task SaveAsync(IEnumerable<StickyNote> notes, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(notes);

        await _saveLock.WaitAsync(cancellationToken);
        try
        {
            var directory = Path.GetDirectoryName(_filePath)
                ?? throw new InvalidOperationException("保存先ディレクトリを特定できません。");
            Directory.CreateDirectory(directory);

            var document = new NoteDocument
            {
                SchemaVersion = CurrentSchemaVersion,
                Notes = notes.ToList()
            };

            var temporaryPath = _filePath + ".tmp";
            try
            {
                await using (var stream = new FileStream(
                    temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None,
                    4096, FileOptions.Asynchronous))
                {
                    await JsonSerializer.SerializeAsync(stream, document, JsonOptions, cancellationToken);
                    await stream.FlushAsync(cancellationToken);
                }

                File.Move(temporaryPath, _filePath, true);
            }
            finally
            {
                if (File.Exists(temporaryPath))
                    File.Delete(temporaryPath);
            }
        }
        finally
        {
            _saveLock.Release();
        }
    }

    private static bool IsHexColor(string? value) =>
        value is { Length: 7 or 9 } && value[0] == '#' && value.Skip(1).All(Uri.IsHexDigit);

    private sealed class NoteDocument
    {
        public NoteDocument() { }

        public int SchemaVersion { get; set; }
        public List<StickyNote>? Notes { get; set; } = [];
    }
}
