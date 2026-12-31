using System.Drawing;
using System.IO;
using System.Text.Json;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Web.WebView2.Core;
using TamaNotch.Services.Dns;

namespace TamaNotch.Services.Bmkg;

/// <summary>
/// Memuat gambar shakemap lewat WebView2 tanpa jendela, menyalin hasilnya, lalu menutup browsernya.
/// Host gambar BMKG (Cloudflare) menolak HttpClient dengan 403 tetapi melayani browser. Jendela BMKG tembus pandang
/// sehingga kontrol WebView2 biasa tidak terlihat di sana; salinan gambar juga tidak menyisakan proses browser.
/// </summary>
public static class ShakemapCapture
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(25);
    private static readonly IntPtr MessageOnlyParent = new(-3); // HWND_MESSAGE
    private const int MaxSide = 2000;

    /// <summary>Harus dipanggil dari thread UI. Melempar bila WebView2 tidak ada, jaringan gagal, atau isinya bukan gambar.</summary>
    public static async Task<ImageSource> LoadAsync(string url)
    {
        var profile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "TAMANOTCH", "BmkgWebView2Profile");
        var options = new CoreWebView2EnvironmentOptions(WebViewDns.BuildArguments(string.Empty));
        var env = await CoreWebView2Environment.CreateAsync(userDataFolder: profile, options: options);
        var controller = await env.CreateCoreWebView2ControllerAsync(MessageOnlyParent);
        try
        {
            controller.ShouldDetectMonitorScaleChanges = false;
            controller.RasterizationScale = 1;
            controller.Bounds = new Rectangle(0, 0, 600, 700);
            var core = controller.CoreWebView2;

            await NavigateAsync(core, url).WaitAsync(Timeout);
            controller.Bounds = new Rectangle(System.Drawing.Point.Empty, await ReadImageSizeAsync(core));

            using var png = new MemoryStream();
            await core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, png).WaitAsync(Timeout);
            return Decode(png);
        }
        finally
        {
            controller.Close();
        }
    }

    private static async Task NavigateAsync(CoreWebView2 core, string url)
    {
        var done = new TaskCompletionSource();
        core.NavigationCompleted += (_, e) =>
        {
            if (e.IsSuccess) done.TrySetResult();
            // 403 bisa berupa halaman verifikasi yang melanjutkan sendiri ke gambarnya; tunggu sampai batas waktu.
            else if (e.HttpStatusCode != 403)
                done.TrySetException(new IOException($"Shakemap: HTTP {e.HttpStatusCode}, {e.WebErrorStatus}"));
        };
        core.Navigate(url);
        await done.Task;
    }

    private static async Task<System.Drawing.Size> ReadImageSizeAsync(CoreWebView2 core)
    {
        var json = await core.ExecuteScriptAsync(
            "document.contentType.startsWith('image/') && document.images[0] ? [document.images[0].naturalWidth, document.images[0].naturalHeight] : null");
        return ParseImageSize(json) ?? throw new IOException("Shakemap: isi halaman bukan gambar");
    }

    /// <summary>Ukuran dari hasil skrip "[lebar,tinggi]"; null bila bukan gambar atau ukurannya tidak wajar.</summary>
    public static System.Drawing.Size? ParseImageSize(string json)
    {
        var size = JsonSerializer.Deserialize<int[]?>(json);
        return size is [> 0 and <= MaxSide, > 0 and <= MaxSide] ? new System.Drawing.Size(size[0], size[1]) : null;
    }

    private static BitmapImage Decode(MemoryStream png)
    {
        png.Position = 0;
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.StreamSource = png;
        image.EndInit();
        image.Freeze();
        return image;
    }
}
