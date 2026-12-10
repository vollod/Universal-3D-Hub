using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;
using Universal3DHub.Models;

namespace Universal3DHub.Services;

public sealed record ThemeOption(AppThemeMode Mode, string Label);

/// <summary>
/// Управляет темой оформления WPF (Система / Светлая / Темная), динамическими кистями,
/// системными цветами контролов и темной рамкой заголовка окна Windows (DWM API).
/// </summary>
public static class ThemeService
{
    private const int DwmwaUseImmutableDarkModeBefore20H1 = 19;
    private const int DwmwaUseImmutableDarkMode = 20;

    private static Func<AppThemeMode>? _currentModeAccessor;
    private static bool _listenerRegistered;
    private static bool _lastAppliedIsDark;

    public static IReadOnlyList<ThemeOption> AvailableOptions { get; } =
    [
        new(AppThemeMode.System, "Система"),
        new(AppThemeMode.Light, "Светлая"),
        new(AppThemeMode.Dark, "Темная")
    ];

    public static bool IsDarkActive => _lastAppliedIsDark;

    public static bool IsSystemDarkTheme()
    {
        try
        {
            var value = Registry.GetValue(
                @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                "AppsUseLightTheme",
                1);
            return value is int intVal && intVal == 0;
        }
        catch
        {
            return false;
        }
    }

    public static bool ResolveIsDark(AppThemeMode mode) => mode switch
    {
        AppThemeMode.Dark => true,
        AppThemeMode.Light => false,
        _ => IsSystemDarkTheme()
    };

    public static void ApplyTheme(AppThemeMode mode)
    {
        var isDark = ResolveIsDark(mode);
        _lastAppliedIsDark = isDark;

        var app = Application.Current;
        if (app is null) return;

        var res = app.Resources;

        // Основные семантические кисти интерфейса
        SetBrush(res, "AppBgBrush", isDark ? "#0B1120" : "#F8FAFC");
        SetBrush(res, "CardBgBrush", isDark ? "#111827" : "#FFFFFF");
        SetBrush(res, "SubtleBgBrush", isDark ? "#1E293B" : "#F8FAFC");
        SetBrush(res, "InputBgBrush", isDark ? "#0F172A" : "#FFFFFF");
        SetBrush(res, "ButtonBgBrush", isDark ? "#1E293B" : "#FFFFFF");
        SetBrush(res, "ButtonHoverBgBrush", isDark ? "#334155" : "#F1F5F9");
        SetBrush(res, "ButtonPressedBgBrush", isDark ? "#475569" : "#E2E8F0");

        SetBrush(res, "BorderBrushToken", isDark ? "#334155" : "#E2E8F0");
        SetBrush(res, "ControlBorderBrush", isDark ? "#475569" : "#CBD5E1");

        SetBrush(res, "PrimaryTextBrush", isDark ? "#F1F5F9" : "#0F172A");
        SetBrush(res, "BodyTextBrush", isDark ? "#E2E8F0" : "#1E293B");
        SetBrush(res, "MutedTextBrush", isDark ? "#94A3B8" : "#475569");
        SetBrush(res, "SubtleTextBrush", isDark ? "#94A3B8" : "#64748B");

        SetBrush(res, "SettingsBtnBgBrush", isDark ? "#1E293B" : "#0F172A");
        SetBrush(res, "SettingsBtnBorderBrush", isDark ? "#475569" : "#0F172A");

        SetBrush(res, "TabSelectedBgBrush", isDark ? "#1E293B" : "#FFFFFF");
        SetBrush(res, "TabIdleBgBrush", isDark ? "#0F172A" : "#F1F5F9");

        SetBrush(res, "UserBubbleBgBrush", isDark ? "#172554" : "#EFF6FF");
        SetBrush(res, "UserBubbleBorderBrush", isDark ? "#1D4ED8" : "#BFDBFE");
        SetBrush(res, "UserBubbleTextBrush", isDark ? "#93C5FD" : "#1E40AF");

        SetBrush(res, "ErrorBgBrush", isDark ? "#2B1215" : "#FEF2F2");
        SetBrush(res, "ErrorTextBrush", isDark ? "#FCA5A5" : "#991B1B");
        SetBrush(res, "ErrorAccentBrush", isDark ? "#DC2626" : "#991B1B");

        SetBrush(res, "CodeBlockBgBrush", isDark ? "#090D16" : "#0F172A");
        SetBrush(res, "CodeInnerBgBrush", isDark ? "#030712" : "#020617");
        SetBrush(res, "CodeOutputBgBrush", "#1E293B");

        // Переопределение системных кистей WPF (ComboBox popup, ListBox, TextBox selection)
        SetBrush(res, SystemColors.WindowBrushKey, isDark ? "#0F172A" : "#FFFFFF");
        SetBrush(res, SystemColors.WindowTextBrushKey, isDark ? "#F1F5F9" : "#0F172A");
        SetBrush(res, SystemColors.ControlBrushKey, isDark ? "#1E293B" : "#F8FAFC");
        SetBrush(res, SystemColors.ControlTextBrushKey, isDark ? "#F1F5F9" : "#0F172A");
        SetBrush(res, SystemColors.GrayTextBrushKey, isDark ? "#64748B" : "#94A3B8");
        SetBrush(res, SystemColors.HighlightBrushKey, "#2563EB");
        SetBrush(res, SystemColors.HighlightTextBrushKey, "#FFFFFF");
        SetBrush(res, SystemColors.InactiveSelectionHighlightBrushKey, isDark ? "#1E3A8A" : "#CBD5E1");
        SetBrush(res, SystemColors.InactiveSelectionHighlightTextBrushKey, isDark ? "#F1F5F9" : "#0F172A");

        foreach (Window win in app.Windows)
        {
            ApplyWindowTitleBarTheme(win, isDark);
        }
    }

    public static void ApplyWindowTitleBarTheme(Window window)
    {
        ApplyWindowTitleBarTheme(window, _lastAppliedIsDark);
    }

    private static void ApplyWindowTitleBarTheme(Window window, bool isDark)
    {
        try
        {
            var hwnd = new WindowInteropHelper(window).Handle;
            if (hwnd == IntPtr.Zero) return;

            var darkFlag = isDark ? 1 : 0;
            var hr = DwmSetWindowAttribute(hwnd, DwmwaUseImmutableDarkMode, ref darkFlag, sizeof(int));
            if (hr != 0)
            {
                _ = DwmSetWindowAttribute(hwnd, DwmwaUseImmutableDarkModeBefore20H1, ref darkFlag, sizeof(int));
            }
        }
        catch
        {
            // Игнорируем на старых версиях Windows без DWM dark mode
        }
    }

    public static void StartSystemThemeListener(Func<AppThemeMode> getCurrentMode)
    {
        _currentModeAccessor = getCurrentMode;
        if (_listenerRegistered) return;

        SystemEvents.UserPreferenceChanged += OnSystemPreferenceChanged;
        _listenerRegistered = true;
    }

    public static void StopSystemThemeListener()
    {
        if (!_listenerRegistered) return;

        SystemEvents.UserPreferenceChanged -= OnSystemPreferenceChanged;
        _listenerRegistered = false;
        _currentModeAccessor = null;
    }

    private static void OnSystemPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category is not (UserPreferenceCategory.General or UserPreferenceCategory.VisualStyle or UserPreferenceCategory.Color))
        {
            return;
        }

        var accessor = _currentModeAccessor;
        if (accessor is null || accessor() != AppThemeMode.System)
        {
            return;
        }

        Application.Current?.Dispatcher.InvokeAsync(() => ApplyTheme(AppThemeMode.System));
    }

    private static void SetBrush(ResourceDictionary resources, object key, string hexColor)
    {
        var color = (Color)ColorConverter.ConvertFromString(hexColor);
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        resources[key] = brush;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);
}
