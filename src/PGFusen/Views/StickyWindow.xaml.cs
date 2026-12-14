using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using PGFusen.Models;

namespace PGFusen.Views;

public partial class StickyWindow : Window
{
    private readonly StickyNote _note;

    public StickyWindow(StickyNote note)
    {
        InitializeComponent();
        _note = note;
        DataContext = note;
        Left = note.Left;
        Top = note.Top;
        Width = note.Width;
        Height = note.Height;
        Topmost = note.IsAlwaysOnTop;
        LocationChanged += (_, _) => { _note.Left = Left; _note.Top = Top; };
        SizeChanged += (_, _) => { _note.Width = Width; _note.Height = Height; };
        Closed += (_, _) => _note.PropertyChanged -= Note_PropertyChanged;
        _note.PropertyChanged += Note_PropertyChanged;
    }

    private void Note_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(StickyNote.IsAlwaysOnTop))
            Topmost = _note.IsAlwaysOnTop;
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed) DragMove();
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
