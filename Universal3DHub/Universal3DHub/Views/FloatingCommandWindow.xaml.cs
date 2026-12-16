using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using Universal3DHub.Models;
using Universal3DHub.Services;
using Universal3DHub.ViewModels;

namespace Universal3DHub.Views;

public partial class FloatingCommandWindow : Window
{
    private readonly AppSettings _settings;
    private readonly Action _restoreMainWindow;

    public FloatingCommandWindow(
        AiCopilotViewModel copilotViewModel,
        AppSettings settings,
        Action restoreMainWindow)
    {
        InitializeComponent();
        _settings = settings;
        _restoreMainWindow = restoreMainWindow;
        DataContext = copilotViewModel;

        RestoreBoundsSafe();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        ThemeService.ApplyWindowTitleBarTheme(this);
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        SaveBoundsSafe();
        base.OnClosing(e);
    }

    private void OnHeaderMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
        {
            DragMove();
            SaveBoundsSafe();
        }
    }

    private void OnRestoreMainClick(object sender, RoutedEventArgs e)
    {
        _restoreMainWindow();
    }

    private void OnCloseButtonClick(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void RestoreBoundsSafe()
    {
        var w = _settings.FloatingCommandWidth;
        var h = _settings.FloatingCommandHeight;
        Width = w >= MinWidth ? w : 420;
        Height = h >= MinHeight ? h : 195;

        var vLeft = SystemParameters.VirtualScreenLeft;
        var vTop = SystemParameters.VirtualScreenTop;
        var vRight = vLeft + SystemParameters.VirtualScreenWidth;
        var vBottom = vTop + SystemParameters.VirtualScreenHeight;

        if (_settings.FloatingCommandLeft is { } savedLeft &&
            _settings.FloatingCommandTop is { } savedTop &&
            savedLeft >= vLeft - 40 &&
            savedLeft <= vRight - 80 &&
            savedTop >= vTop - 20 &&
            savedTop <= vBottom - 60)
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = savedLeft;
            Top = savedTop;
        }
        else
        {
            var work = SystemParameters.WorkArea;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = Math.Max(work.Left, work.Right - Width - 24);
            Top = work.Top + 24;
        }
    }

    private void SaveBoundsSafe()
    {
        if (double.IsNaN(Left) || double.IsNaN(Top))
        {
            return;
        }

        _settings.FloatingCommandLeft = Left;
        _settings.FloatingCommandTop = Top;
        _settings.FloatingCommandWidth = ActualWidth > 0 ? ActualWidth : Width;
        _settings.FloatingCommandHeight = ActualHeight > 0 ? ActualHeight : Height;
        _settings.Save();
    }
}
