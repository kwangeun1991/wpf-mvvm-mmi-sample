using System.IO;
using System.Windows;
using WpfMvvmSample.Services;
using WpfMvvmSample.ViewModels;

namespace WpfMvvmSample.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        // Composition root: choose the implementations here.
        var databasePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "WpfMvvmSample",
            "recipes.db");

        DataContext = new MainViewModel(
            new SecsGemEquipmentService(new SimulatedEquipment()),
            new SqliteRecipeRepository(databasePath));
    }
}
