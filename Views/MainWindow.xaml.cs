using System.Windows;
using WpfMvvmSample.Services;
using WpfMvvmSample.ViewModels;

namespace WpfMvvmSample.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        // Composition root: choose the equipment implementation here.
        DataContext = new MainViewModel(new FakeEquipmentService());
    }
}
