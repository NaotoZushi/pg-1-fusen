using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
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
        if (e.ChangedButton != MouseButton.Left || e.ButtonState != MouseButtonState.Pressed)
            return;

        // ヘッダー内のボタンやチェックボックスは操作を優先する。
        // 判定範囲をヘッダー自身までに限定し、Window(Control)を誤検出しない。
        if (IsInteractiveElement(e.OriginalSource as DependencyObject, sender as DependencyObject))
            return;

        e.Handled = true;
        try
        {
            DragMove();
        }
        catch (InvalidOperationException)
        {
            // マウスボタンが離れた場合など、DragMove を開始できない状況は無視する。
        }
    }

    private static bool IsInteractiveElement(DependencyObject? element, DependencyObject? boundary)
    {
        while (element is not null && !ReferenceEquals(element, boundary))
        {
            if (element is Control)
                return true;

            element = element is Visual or Visual3D
                ? VisualTreeHelper.GetParent(element)
                : LogicalTreeHelper.GetParent(element);
        }

        return false;
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
