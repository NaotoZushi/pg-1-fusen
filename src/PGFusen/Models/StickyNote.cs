using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace PGFusen.Models;

/// <summary>付箋1件分の画面・データ状態。</summary>
public sealed class StickyNote : INotifyPropertyChanged
{
    private string _text = string.Empty;
    private string _color = "#FFF9A6";
    private string _frameColor = "#374151";
    private string _frameShape = "角丸";
    private double _left = 120;
    private double _top = 120;
    private double _width = 260;
    private double _height = 220;
    private bool _isAlwaysOnTop;
    private bool _isSearchMatch;
    private bool _isSearchSelected;

    public Guid Id { get; init; } = Guid.NewGuid();

    public string Text { get => _text; set => SetField(ref _text, value); }
    public string Color { get => _color; set => SetField(ref _color, value); }
    /// <summary>付箋の外枠色。</summary>
    public string FrameColor { get => _frameColor; set => SetField(ref _frameColor, value); }
    /// <summary>付箋の外枠形状（角丸・角型・丸型）。</summary>
    public string FrameShape
    {
        get => _frameShape;
        set => SetField(ref _frameShape, value is "角丸" or "角型" or "丸型" ? value : "角丸");
    }
    public double Left { get => _left; set => SetField(ref _left, value); }
    public double Top { get => _top; set => SetField(ref _top, value); }
    public double Width { get => _width; set => SetField(ref _width, Math.Max(180, value)); }
    public double Height { get => _height; set => SetField(ref _height, Math.Max(140, value)); }
    public bool IsAlwaysOnTop { get => _isAlwaysOnTop; set => SetField(ref _isAlwaysOnTop, value); }

    /// <summary>現在の検索語に一致するか。表示専用で保存対象には含めない。</summary>
    [JsonIgnore]
    public bool IsSearchMatch { get => _isSearchMatch; set => SetField(ref _isSearchMatch, value); }

    /// <summary>現在選択中の検索結果か。表示専用で保存対象には含めない。</summary>
    [JsonIgnore]
    public bool IsSearchSelected { get => _isSearchSelected; set => SetField(ref _isSearchSelected, value); }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
