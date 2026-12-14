using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PGFusen.Models;

/// <summary>付箋1件分の画面・データ状態。</summary>
public sealed class StickyNote : INotifyPropertyChanged
{
    private string _text = string.Empty;
    private string _color = "#FFF9A6";
    private double _left = 120;
    private double _top = 120;
    private double _width = 260;
    private double _height = 220;
    private bool _isAlwaysOnTop;

    public Guid Id { get; init; } = Guid.NewGuid();

    public string Text { get => _text; set => SetField(ref _text, value); }
    public string Color { get => _color; set => SetField(ref _color, value); }
    public double Left { get => _left; set => SetField(ref _left, value); }
    public double Top { get => _top; set => SetField(ref _top, value); }
    public double Width { get => _width; set => SetField(ref _width, Math.Max(180, value)); }
    public double Height { get => _height; set => SetField(ref _height, Math.Max(140, value)); }
    public bool IsAlwaysOnTop { get => _isAlwaysOnTop; set => SetField(ref _isAlwaysOnTop, value); }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
