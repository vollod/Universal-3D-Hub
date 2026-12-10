using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Universal3DHub.Services;
using Universal3DHub.ViewModels;

namespace Universal3DHub.Views;

public partial class MainWindow : Window
{
    private const int HotkeyCaptureId = 9001;
    private const uint ModControlShift = 0x0002 | 0x0004;
    private const uint VkF9 = 0x78;

    private readonly MainViewModel _viewModel;
    private HwndSource? _hwndSource;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = _viewModel;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var helper = new WindowInteropHelper(this);
        _hwndSource = HwndSource.FromHwnd(helper.Handle);
        _hwndSource?.AddHook(WndProc);
        _ = RegisterHotKey(helper.Handle, HotkeyCaptureId, ModControlShift, VkF9);
        ThemeService.ApplyWindowTitleBarTheme(this);
    }

    protected override void OnClosed(EventArgs e)
    {
        if (_hwndSource is not null)
        {
            var helper = new WindowInteropHelper(this);
            _ = UnregisterHotKey(helper.Handle, HotkeyCaptureId);
            _hwndSource.RemoveHook(WndProc);
            _hwndSource = null;
        }
        base.OnClosed(e);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        const int WmHotkey = 0x0312;
        if (msg == WmHotkey && wParam.ToInt32() == HotkeyCaptureId)
        {
            _viewModel.Copilot.CaptureActiveWindowScreenshot();
            handled = true;
        }
        return IntPtr.Zero;
    }

    private void OnOpenSettingsClick(object sender, RoutedEventArgs e)
    {
        var settingsVm = new SettingsViewModel(_viewModel.Settings);
        var dialog = new SettingsWindow(settingsVm)
        {
            Owner = this
        };

        if (dialog.ShowDialog() == true)
        {
            _viewModel.UpdateSettings(settingsVm.EditableSettings);
        }
    }

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
