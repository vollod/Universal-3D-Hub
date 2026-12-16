using System.Windows;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Universal3DHub.ViewModels;
using Universal3DHub.Views;

namespace Universal3DHub;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var settings = AppSettings.Load();
        var mainViewModel = new MainViewModel(settings);

        ThemeService.ApplyTheme(settings.ThemeMode);
        ThemeService.StartSystemThemeListener(() => mainViewModel.Settings.ThemeMode);

        var mainWindow = new MainWindow(mainViewModel);
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        MainWindow = mainWindow;
        mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        ThemeService.StopSystemThemeListener();
        base.OnExit(e);
    }
}
