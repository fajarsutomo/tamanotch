using System.Diagnostics;
using System.Windows.Media;

namespace TamaNotch.ViewModels;

/// <summary>Pratinjau shakemap gempa terbaru di jendela BMKG; gambar baru diunduh saat panelnya dibuka.</summary>
public partial class MainViewModel
{
    private Func<string, Task<ImageSource>> _shakemapLoader = Services.Bmkg.BmkgService.DownloadImageAsync;
    private ImageSource? _shakemapImage;
    private string _shakemapStatus = string.Empty;
    private string? _shakemapRequestedUrl;

    /// <summary>Pengunduh gambar yang bisa diganti di tes.</summary>
    public void SetShakemapLoader(Func<string, Task<ImageSource>> loader) => _shakemapLoader = loader;

    /// <summary>Panel disembunyikan bila gempa terbaru tidak punya shakemap (BMKG tidak selalu menyertakannya).</summary>
    public bool ShowShakemapPanel => IsShowingShakemap && LatestEarthquake?.HasShakemap == true;

    public ImageSource? ShakemapImage
    {
        get => _shakemapImage;
        private set => SetProperty(ref _shakemapImage, value);
    }

    /// <summary>Keterangan pengganti gambar selama memuat atau bila gagal; kosong bila gambar tampil.</summary>
    public string ShakemapStatus
    {
        get => _shakemapStatus;
        private set
        {
            if (SetProperty(ref _shakemapStatus, value)) OnPropertyChanged(nameof(HasShakemapStatus));
        }
    }

    public bool HasShakemapStatus => _shakemapStatus.Length > 0;

    /// <summary>Dipanggil saat panel dibuka/ditutup dan saat data gempa berganti.</summary>
    private void RefreshShakemap()
    {
        OnPropertyChanged(nameof(ShowShakemapPanel));
        // Unduhan yang gagal hanya diulang saat panel dibuka lagi, bukan di setiap pembaruan data.
        if (!IsShowingShakemap && ShakemapImage == null) _shakemapRequestedUrl = null;
        if (ShowShakemapPanel) _ = LoadShakemapAsync(LatestEarthquake!.ShakemapUrl);
    }

    public async Task LoadShakemapAsync(string url)
    {
        if (_shakemapRequestedUrl == url) return;
        _shakemapRequestedUrl = url;
        ShakemapImage = null;
        ShakemapStatus = "Memuat shakemap...";
        try
        {
            var image = await _shakemapLoader(url);
            if (_shakemapRequestedUrl != url) return; // gempa sudah berganti selama mengunduh
            ShakemapImage = image;
            ShakemapStatus = string.Empty;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Shakemap] {ex.Message}");
            if (_shakemapRequestedUrl != url) return;
            ShakemapStatus = "Gambar tidak bisa dimuat di sini. Klik untuk membukanya di browser.";
        }
    }
}
