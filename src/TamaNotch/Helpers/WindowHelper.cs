using Size = System.Windows.Size;
using Point = System.Windows.Point;
using Rect = System.Windows.Rect;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace TamaNotch.Helpers;

public static class WindowHelper
{
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TRANSPARENT = 0x00000020;
    private const int WS_EX_TOOLWINDOW = 0x00000080;

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

    public static void SetClickThrough(Window window, bool clickThrough)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;

        int extendedStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
        if (clickThrough)
        {
            SetWindowLong(hwnd, GWL_EXSTYLE, extendedStyle | WS_EX_TRANSPARENT);
        }
        else
        {
            SetWindowLong(hwnd, GWL_EXSTYLE, extendedStyle & ~WS_EX_TRANSPARENT);
        }
    }

    public static void SetToolWindow(Window window)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;

        int extendedStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
        SetWindowLong(hwnd, GWL_EXSTYLE, extendedStyle | WS_EX_TOOLWINDOW);
    }

    /// <summary>
    /// Geser jendela secukupnya agar masuk area kerja layarnya (bukan melompat ke tengah atau ke tepi atas).
    /// </summary>
    public static void EnsureInVisibleScreen(Window window)
    {
        var area = GetWorkArea(window);
        double left = ClampToArea(window.Left, window.ActualWidth, area.Left, area.Right);
        double top = ClampToArea(window.Top, window.ActualHeight, area.Top, area.Bottom);
        if (left != window.Left) window.Left = left;
        if (top != window.Top) window.Top = top;
    }

    /// <summary>
    /// Area kerja (di luar taskbar) layar tempat jendela berada, dalam satuan WPF. Layar dicari dari handle jendela,
    /// bukan dari Left/Top: Left/Top bersatuan DIP sedangkan Screen.FromPoint memakai piksel fisik, sehingga pada
    /// skala tampilan di atas 100% atau multi-monitor bisa memilih layar yang salah.
    /// </summary>
    public static Rect GetWorkArea(Window window)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        var screen = hwnd != IntPtr.Zero
            ? System.Windows.Forms.Screen.FromHandle(hwnd)
            : System.Windows.Forms.Screen.PrimaryScreen;
        if (screen == null) return new Rect(0, 0, 1280, 720);

        var source = PresentationSource.FromVisual(window);
        double dpiX = source?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;
        double dpiY = source?.CompositionTarget?.TransformToDevice.M22 ?? 1.0;
        var wa = screen.WorkingArea;
        return new Rect(wa.Left / dpiX, wa.Top / dpiY, wa.Width / dpiX, wa.Height / dpiY);
    }

    /// <summary>Posisi satu sumbu yang digeser secukupnya agar [pos, pos+size] masuk [min, max]; tepi awal didahulukan.</summary>
    public static double ClampToArea(double pos, double size, double min, double max)
    {
        if (pos + size > max) pos = max - size;
        if (pos < min) pos = min;
        return pos;
    }

    /// <summary>
    /// Posisi jendela mode penuh yang dibuka dari bilah mini di <paramref name="anchor"/>. Bila tidak muat ke kanan, jendela
    /// melebar ke kiri (tepi kanan sejajar bilah mini); bila tidak muat ke bawah, jendela membuka ke atas (tepi bawah sejajar
    /// bilah mini). Hasil akhir tetap dijepit ke dalam area kerja.
    /// </summary>
    public static Point PlaceExpanded(Rect area, Point anchor, Size mini, Size expanded)
    {
        double left = anchor.X;
        if (left + expanded.Width > area.Right) left = anchor.X + mini.Width - expanded.Width;

        double top = anchor.Y;
        if (top + expanded.Height > area.Bottom) top = anchor.Y + mini.Height - expanded.Height;

        return new Point(
            ClampToArea(left, expanded.Width, area.Left, area.Right),
            ClampToArea(top, expanded.Height, area.Top, area.Bottom));
    }

    public static void DockToTopBezel(Window window)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        var screen = hwnd != IntPtr.Zero
            ? System.Windows.Forms.Screen.FromHandle(hwnd)
            : System.Windows.Forms.Screen.PrimaryScreen;
        if (screen == null) return;

        var bounds = screen.Bounds;

        var source = PresentationSource.FromVisual(window);
        double dpiX = source?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;
        double dpiY = source?.CompositionTarget?.TransformToDevice.M22 ?? 1.0;

        double screenLeft = bounds.Left / dpiX;
        double screenTop = bounds.Top / dpiY;
        double screenWidth = bounds.Width / dpiX;

        if (window.Left < screenLeft || window.Left + window.ActualWidth > screenLeft + screenWidth)
        {
            window.Left = CalculateLeft(screenLeft, screenWidth, window.ActualWidth, HorizontalOffsetPercent);
        }

        window.Top = screenTop;
    }

    /// <summary>Ukuran area kerja (di luar taskbar) layar tempat jendela berada, dalam satuan WPF.</summary>
    public static Size GetWorkAreaSize(Window window)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        var screen = hwnd != IntPtr.Zero
            ? System.Windows.Forms.Screen.FromHandle(hwnd)
            : System.Windows.Forms.Screen.PrimaryScreen;
        if (screen == null) return new Size(1280, 720);

        var source = PresentationSource.FromVisual(window);
        double dpiX = source?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;
        double dpiY = source?.CompositionTarget?.TransformToDevice.M22 ?? 1.0;
        return new Size(screen.WorkingArea.Width / dpiX, screen.WorkingArea.Height / dpiY);
    }

    public static void CenterAtTopBezel(Window window)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        var screen = hwnd != IntPtr.Zero
            ? System.Windows.Forms.Screen.FromHandle(hwnd)
            : System.Windows.Forms.Screen.PrimaryScreen;
        if (screen == null) return;

        var bounds = screen.Bounds;

        var source = PresentationSource.FromVisual(window);
        double dpiX = source?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;
        double dpiY = source?.CompositionTarget?.TransformToDevice.M22 ?? 1.0;

        double screenLeft = bounds.Left / dpiX;
        double screenTop = bounds.Top / dpiY;
        double screenWidth = bounds.Width / dpiX;
        double width = window.ActualWidth > 0 ? window.ActualWidth : (double.IsNaN(window.Width) ? 0 : window.Width);

        window.Left = CalculateLeft(screenLeft, screenWidth, width, HorizontalOffsetPercent);
        window.Top = screenTop;
    }

    /// <summary>Geser horizontal notch dari tengah layar, dalam persen lebar layar (negatif = kiri, positif = kanan).</summary>
    public static double HorizontalOffsetPercent { get; set; }

    public const double MaxHorizontalOffsetPercent = 50;

    /// <summary>Posisi kiri jendela: tengah layar digeser <paramref name="offsetPercent"/> persen lebar layar, tetap di dalam layar.</summary>
    public static double CalculateLeft(double screenLeft, double screenWidth, double windowWidth, double offsetPercent)
    {
        double offset = Math.Clamp(offsetPercent, -MaxHorizontalOffsetPercent, MaxHorizontalOffsetPercent);
        double left = screenLeft + (screenWidth - windowWidth) / 2.0 + screenWidth * offset / 100.0;
        double maxLeft = screenLeft + Math.Max(0, screenWidth - windowWidth);
        return Math.Clamp(left, screenLeft, maxLeft);
    }
}
