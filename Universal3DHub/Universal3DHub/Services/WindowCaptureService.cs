using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Universal3DHub.Models;

namespace Universal3DHub.Services;

public sealed record WindowCaptureResult(
    string WindowTitle,
    string Base64Png,
    BitmapSource Thumbnail,
    int Width,
    int Height);

public sealed record QaCapturedView(string View, string Path);

/// <summary>
/// Захват скриншота активного окна (через Win32 PrintWindow/BitBlt) в Base64 PNG
/// без внешних NuGet-зависимостей — для VLM-инспекции интерфейса ModKit или 3D-вьюпорта.
/// </summary>
public sealed class WindowCaptureService
{
    public WindowCaptureResult CaptureActiveOrContextWindow(CopilotContext preferredContext)
    {
        var targetHwnd = ResolveTargetWindowHandle(preferredContext, out var title);
        if (targetHwnd == IntPtr.Zero)
        {
            throw new InvalidOperationException("Не найдено ни одного видимого окна для захвата скриншота.");
        }

        if (!NativeMethods.GetWindowRect(targetHwnd, out var rect))
        {
            throw new InvalidOperationException($"Не удалось получить размеры окна '{title}'.");
        }

        var width = Math.Max(1, rect.Right - rect.Left);
        var height = Math.Max(1, rect.Bottom - rect.Top);

        var bgraBytes = CaptureHwndBgra32(targetHwnd, width, height);
        var source = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, bgraBytes, width * 4);
        source.Freeze();

        // Ограничиваем максимальную сторону до 1600px для быстрой отправки в локальный VLM
        BitmapSource prepared = source;
        if (width > 1600 || height > 1600)
        {
            var scale = Math.Min(1600.0 / width, 1600.0 / height);
            var scaled = new TransformedBitmap(source, new ScaleTransform(scale, scale));
            prepared = new FormatConvertedBitmap(scaled, PixelFormats.Bgra32, null, 0);
            prepared.Freeze();
        }

        using var ms = new MemoryStream();
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(prepared));
        encoder.Save(ms);

        var base64 = Convert.ToBase64String(ms.ToArray());
        return new WindowCaptureResult(
            string.IsNullOrWhiteSpace(title) ? "Окно Windows" : title,
            base64,
            prepared,
            prepared.PixelWidth,
            prepared.PixelHeight);
    }

    public WindowCaptureResult? ComposeQaCollageFromFiles(
        IReadOnlyList<QaCapturedView> views,
        string? outputCollagePath = null,
        int canvasSize = 1024)
    {
        var existing = views
            .Where(v => !string.IsNullOrWhiteSpace(v.Path) && File.Exists(v.Path))
            .Take(4)
            .ToList();

        if (existing.Count == 0)
        {
            return null;
        }

        var size = Math.Clamp(canvasSize, 512, 1600);
        var cell = size / 2;
        var visual = new DrawingVisual();

        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(22, 25, 34)), null, new Rect(0, 0, size, size));

            for (var i = 0; i < existing.Count; i++)
            {
                var col = i % 2;
                var row = i / 2;
                var rect = new Rect(col * cell + 2, row * cell + 2, cell - 4, cell - 4);

                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.UriSource = new Uri(Path.GetFullPath(existing[i].Path), UriKind.Absolute);
                bmp.EndInit();
                bmp.Freeze();

                dc.DrawImage(bmp, rect);

                try
                {
                    var label = existing[i].View.ToUpperInvariant();
                    var ft = new FormattedText(
                        label,
                        System.Globalization.CultureInfo.InvariantCulture,
                        FlowDirection.LeftToRight,
                        new Typeface("Segoe UI"),
                        14,
                        Brushes.White,
                        1.0);
                    var badgeRect = new Rect(rect.X + 8, rect.Y + 8, ft.Width + 14, ft.Height + 6);
                    dc.DrawRoundedRectangle(
                        new SolidColorBrush(Color.FromArgb(185, 15, 23, 42)),
                        null,
                        badgeRect,
                        4,
                        4);
                    dc.DrawText(ft, new Point(badgeRect.X + 7, badgeRect.Y + 3));
                }
                catch
                {
                    // Шрифт может быть недоступен в изолированном раннере — продолжаем без подписи
                }
            }
        }

        var rtb = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(visual);
        rtb.Freeze();

        using var ms = new MemoryStream();
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(rtb));
        encoder.Save(ms);
        var pngBytes = ms.ToArray();

        if (!string.IsNullOrWhiteSpace(outputCollagePath))
        {
            var dir = Path.GetDirectoryName(outputCollagePath);
            if (!string.IsNullOrWhiteSpace(dir)) Directory.CreateDirectory(dir);
            File.WriteAllBytes(outputCollagePath, pngBytes);
        }

        return new WindowCaptureResult(
            $"QA 4-ракурса ({string.Join(", ", existing.Select(e => e.View))})",
            Convert.ToBase64String(pngBytes),
            rtb,
            size,
            size);
    }

    private static IntPtr ResolveTargetWindowHandle(CopilotContext preferredContext, out string title)
    {
        var currentPid = Environment.ProcessId;
        var fgHwnd = NativeMethods.GetForegroundWindow();

        // 1. Если в фокусе уже внешнее окно (например, нажата глобальная горячая клавиша Ctrl+Shift+F9)
        if (fgHwnd != IntPtr.Zero && NativeMethods.IsWindowVisible(fgHwnd) && !NativeMethods.IsIconic(fgHwnd))
        {
            _ = NativeMethods.GetWindowThreadProcessId(fgHwnd, out var fgPid);
            if (fgPid != currentPid)
            {
                title = GetWindowTitle(fgHwnd);
                return fgHwnd;
            }
        }

        // 2. Иначе ищем открытое окно целевого 3D-приложения по выбранному контексту
        var candidates = EnumerateTopLevelWindows(currentPid);
        var keywords = preferredContext switch
        {
            CopilotContext.Blender => ["blender"],
            CopilotContext.Max3ds => ["3ds max", "autodesk 3ds"],
            CopilotContext.DAZ => ["daz studio", "daz 3d"],
            CopilotContext.ModKit => ["inzoi", "modkit"],
            CopilotContext.Unreal => ["unreal editor", "unreal engine", "unrealeditor"],
            CopilotContext.Unity => ["unity", "unity editor"],
            _ => Array.Empty<string>()
        };

        foreach (var (hwnd, winTitle) in candidates)
        {
            var lower = winTitle.ToLowerInvariant();
            if (keywords.Any(k => lower.Contains(k, StringComparison.Ordinal)))
            {
                title = winTitle;
                return hwnd;
            }
        }

        // 3. Fallback: самое верхнее видимое окно другого приложения
        if (candidates.Count > 0)
        {
            title = candidates[0].Title;
            return candidates[0].Hwnd;
        }

        // 4. Последний резерв — текущее foreground-окно
        title = GetWindowTitle(fgHwnd);
        return fgHwnd;
    }

    private static List<(IntPtr Hwnd, string Title)> EnumerateTopLevelWindows(int excludePid)
    {
        var result = new List<(IntPtr, string)>();

        NativeMethods.EnumWindows((hwnd, lParam) =>
        {
            if (!NativeMethods.IsWindowVisible(hwnd) || NativeMethods.IsIconic(hwnd))
            {
                return true;
            }

            NativeMethods.GetWindowThreadProcessId(hwnd, out var pid);
            if (pid == excludePid)
            {
                return true;
            }

            var title = GetWindowTitle(hwnd);
            if (string.IsNullOrWhiteSpace(title) || title == "Program Manager")
            {
                return true;
            }

            if (NativeMethods.GetWindowRect(hwnd, out var r) && (r.Right - r.Left) > 200 && (r.Bottom - r.Top) > 150)
            {
                result.Add((hwnd, title));
            }
            return true;
        }, IntPtr.Zero);

        return result;
    }

    private static string GetWindowTitle(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero) return string.Empty;
        var len = NativeMethods.GetWindowTextLength(hwnd);
        if (len <= 0) return string.Empty;
        var sb = new StringBuilder(len + 1);
        _ = NativeMethods.GetWindowText(hwnd, sb, sb.Capacity);
        return sb.ToString();
    }

    private static byte[] CaptureHwndBgra32(IntPtr hwnd, int width, int height)
    {
        var hdcWindow = NativeMethods.GetWindowDC(hwnd);
        var hdcMem = NativeMethods.CreateCompatibleDC(hdcWindow);
        var hBitmap = NativeMethods.CreateCompatibleBitmap(hdcWindow, width, height);
        var hOld = NativeMethods.SelectObject(hdcMem, hBitmap);

        try
        {
            // PW_RENDERFULLCONTENT = 2 позволяет захватывать OpenGL/DirectX/WPF окна корректно
            var printed = NativeMethods.PrintWindow(hwnd, hdcMem, 2);
            if (!printed)
            {
                NativeMethods.BitBlt(hdcMem, 0, 0, width, height, hdcWindow, 0, 0, NativeMethods.SRCCOPY);
            }

            var bmi = new NativeMethods.BITMAPINFO
            {
                bmiHeader = new NativeMethods.BITMAPINFOHEADER
                {
                    biSize = (uint)Marshal.SizeOf<NativeMethods.BITMAPINFOHEADER>(),
                    biWidth = width,
                    biHeight = -height, // Top-down DIB
                    biPlanes = 1,
                    biBitCount = 32,
                    biCompression = 0 // BI_RGB
                }
            };

            var buffer = new byte[width * height * 4];
            var scanLines = NativeMethods.GetDIBits(hdcMem, hBitmap, 0, (uint)height, buffer, ref bmi, 0);
            if (scanLines == 0)
            {
                throw new InvalidOperationException("GetDIBits вернул 0 строк при захвате окна.");
            }

            return buffer;
        }
        finally
        {
            NativeMethods.SelectObject(hdcMem, hOld);
            NativeMethods.DeleteObject(hBitmap);
            NativeMethods.DeleteDC(hdcMem);
            NativeMethods.ReleaseDC(hwnd, hdcWindow);
        }
    }

    private static class NativeMethods
    {
        public const int SRCCOPY = 0x00CC0020;

        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct BITMAPINFOHEADER
        {
            public uint biSize;
            public int biWidth;
            public int biHeight;
            public ushort biPlanes;
            public ushort biBitCount;
            public uint biCompression;
            public uint biSizeImage;
            public int biXPelsPerMeter;
            public int biYPelsPerMeter;
            public uint biClrUsed;
            public uint biClrImportant;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct BITMAPINFO
        {
            public BITMAPINFOHEADER bmiHeader;
            public uint bmiColors;
        }

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out int lpdwProcessId);

        [DllImport("user32.dll")]
        public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        public static extern IntPtr GetWindowDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("user32.dll")]
        public static extern bool PrintWindow(IntPtr hwnd, IntPtr hdcBlt, uint nFlags);

        [DllImport("gdi32.dll")]
        public static extern IntPtr CreateCompatibleDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        public static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        public static extern IntPtr CreateCompatibleBitmap(IntPtr hdc, int cx, int cy);

        [DllImport("gdi32.dll")]
        public static extern IntPtr SelectObject(IntPtr hdc, IntPtr h);

        [DllImport("gdi32.dll")]
        public static extern bool DeleteObject(IntPtr ho);

        [DllImport("gdi32.dll")]
        public static extern bool BitBlt(IntPtr hdc, int x, int y, int cx, int cy, IntPtr hdcSrc, int x1, int y1, int rop);

        [DllImport("gdi32.dll")]
        public static extern int GetDIBits(IntPtr hdc, IntPtr hbm, uint start, uint cLines, [Out] byte[] lpvBits, ref BITMAPINFO lpbmi, uint usage);
    }
}
