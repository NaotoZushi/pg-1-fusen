using System.Windows;
using PGFusen.ViewModels;

namespace PGFusen.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainViewModel();
    }
}
