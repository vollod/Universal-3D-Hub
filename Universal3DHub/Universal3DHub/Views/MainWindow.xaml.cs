using System.ComponentModel;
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

    private static readonly IntPtr HwndBottom = new(1);
    private const uint SwpNosize = 0x0001;
    private const uint SwpNomove = 0x0002;
    private const uint SwpNoactivate = 0x0010;

    private readonly MainViewModel _viewModel;
    private HwndSource? _hwndSource;
    private FloatingCommandWindow? _floatingCommandWindow;
    private double _savedNormalWidth = 1420;
    private double _savedNormalMinWidth = 1120;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = _viewModel;
        _viewModel.YieldFocusRequested += OnYieldFocusRequested;
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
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
        _viewModel.YieldFocusRequested -= OnYieldFocusRequested;
        _viewModel.PropertyChanged -= OnViewModelPropertyChanged;

        if (_floatingCommandWindow is not null)
        {
            _floatingCommandWindow.Closed -= OnFloatingWindowClosed;
            _floatingCommandWindow.Close();
            _floatingCommandWindow = null;
        }

        if (_hwndSource is not null)
        {
            var helper = new WindowInteropHelper(this);
            _ = UnregisterHotKey(helper.Handle, HotkeyCaptureId);
            _hwndSource.RemoveHook(WndProc);
            _hwndSource = null;
        }
        base.OnClosed(e);
    }

    private void OnYieldFocusRequested()
    {
        Dispatcher.BeginInvoke(() =>
        {
            if (WindowState == WindowState.Minimized)
            {
                return;
            }

            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd != IntPtr.Zero)
            {
                _ = SetWindowPos(hwnd, HwndBottom, 0, 0, 0, 0, SwpNomove | SwpNosize | SwpNoactivate);
            }
        });
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.IsCompactMode))
        {
            if (_viewModel.IsCompactMode)
            {
                if (Width > 680)
                {
                    _savedNormalWidth = Width;
                }
                if (MinWidth > 600)
                {
                    _savedNormalMinWidth = MinWidth;
                }

                MinWidth = 460;
                if (WindowState == WindowState.Normal)
                {
                    Width = 560;
                }
            }
            else
            {
                MinWidth = _savedNormalMinWidth;
                if (WindowState == WindowState.Normal)
                {
                    Width = Math.Max(_savedNormalWidth, _savedNormalMinWidth);
                }
            }
            return;
        }

        if (e.PropertyName == nameof(MainViewModel.IsFloatingCommandOpen))
        {
            SyncFloatingCommandWindow(_viewModel.IsFloatingCommandOpen);
        }
    }

    private void SyncFloatingCommandWindow(bool open)
    {
        if (open)
        {
            if (_floatingCommandWindow is null)
            {
                _floatingCommandWindow = new FloatingCommandWindow(
                    _viewModel.Copilot,
                    _viewModel.Settings,
                    RestoreMainWindowFromFloating);
                _floatingCommandWindow.Closed += OnFloatingWindowClosed;
                _floatingCommandWindow.Show();
                _floatingCommandWindow.CommandTextBox.Focus();
            }
            else
            {
                if (_floatingCommandWindow.WindowState == WindowState.Minimized)
                {
                    _floatingCommandWindow.WindowState = WindowState.Normal;
                }
                _floatingCommandWindow.Show();
                _floatingCommandWindow.Activate();
                _floatingCommandWindow.CommandTextBox.Focus();
            }
        }
        else if (_floatingCommandWindow is not null)
        {
            _floatingCommandWindow.Closed -= OnFloatingWindowClosed;
            _floatingCommandWindow.Close();
            _floatingCommandWindow = null;
        }
    }

    private void OnFloatingWindowClosed(object? sender, EventArgs e)
    {
        if (_floatingCommandWindow is not null)
        {
            _floatingCommandWindow.Closed -= OnFloatingWindowClosed;
            _floatingCommandWindow = null;
        }
        _viewModel.IsFloatingCommandOpen = false;
    }

    private void RestoreMainWindowFromFloating()
    {
        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }
        Activate();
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
        using var settingsVm = new SettingsViewModel(_viewModel.Settings);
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

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
}
