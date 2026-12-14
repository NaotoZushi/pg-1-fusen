using System.IO;
using PGFusen.Models;

namespace PGFusen.Services;

/// <summary>付箋データの手動・定期バックアップと復元を管理する。</summary>
public sealed class BackupService
{
    private const int RetainedAutomaticBackups = 14;
    private readonly string _backupDirectory;

    public BackupService(string? backupDirectory = null)
    {
        _backupDirectory = backupDirectory ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PGFusen", "Backups");
    }

    public string BackupDirectory => _backupDirectory;

    /// <summary>指定した場所に手動バックアップを保存する。</summary>
    public Task SaveBackupAsync(string path, IEnumerable<StickyNote> notes, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(notes);
        return new NoteStore(path).SaveAsync(notes, cancellationToken);
    }

    /// <summary>バックアップファイルを検証して読み込む。</summary>
    public IReadOnlyList<StickyNote> LoadBackup(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        return new NoteStore(path).Load();
    }

    /// <summary>最後の自動バックアップから指定時間が経過しているか判定する。</summary>
    public bool IsAutomaticBackupDue(TimeSpan interval)
    {
        if (!Directory.Exists(_backupDirectory)) return true;
        var latest = Directory.GetFiles(_backupDirectory, "automatic-*.json")
            .Select(File.GetLastWriteTimeUtc).DefaultIfEmpty(DateTime.MinValue).Max();
        return DateTime.UtcNow - latest >= interval;
    }

    /// <summary>自動バックアップを作成し、古い自動バックアップを整理する。</summary>
    public async Task<string> CreateAutomaticBackupAsync(IEnumerable<StickyNote> notes, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(notes);
        Directory.CreateDirectory(_backupDirectory);
        var path = Path.Combine(_backupDirectory, $"automatic-{DateTime.UtcNow:yyyyMMdd-HHmmssfff}.json");
        await new NoteStore(path).SaveAsync(notes, cancellationToken);
        var oldBackups = Directory.GetFiles(_backupDirectory, "automatic-*.json")
            .OrderByDescending(File.GetLastWriteTimeUtc).Skip(RetainedAutomaticBackups);
        foreach (var oldBackup in oldBackups) File.Delete(oldBackup);
        return path;
    }
}