using TamaNotch.Models;

namespace TamaNotch.ViewModels;

/// <summary>Pemutar bawaan TAMANOTCH (WebView2) yang terakhir melaporkan sedang memutar.</summary>
public enum InAppPlayer
{
    None,
    Spotify,
    YouTubeMusic,
    Other
}

/// <summary>
/// Lirik satu baris di notch idle menggantikan mata (opsional di Pengaturan). Hanya untuk Spotify dan YouTube Music:
/// posisi lagunya dilaporkan pemutar sehingga baris yang tampil tepat waktu. Radio dan browser tidak ikut.
/// </summary>
public partial class MainViewModel
{
    private InAppPlayer _lastInAppPlayer;
    private string? _lyricsTrackKey;
    private bool _showLyricNotch;

    /// <summary>Lebar tetap notch lirik (DIP), supaya kapsul tidak berubah ukuran di setiap baris.</summary>
    public double LyricNotchWidth => Math.Clamp(System.Windows.SystemParameters.PrimaryScreenWidth * 0.26, 260, 420);

    public double LyricNotchMaxTextWidth => LyricNotchWidth - 28;

    public bool ShowLyricNotch => _showLyricNotch;

    public string LyricNotchTooltip => CurrentTrack == null
        ? string.Empty
        : string.IsNullOrWhiteSpace(CurrentTrack.Artist) ? CurrentTrack.Title : $"{CurrentTrack.Artist} - {CurrentTrack.Title}";

    /// <summary>
    /// Sumber yang posisinya presisi: aplikasi Spotify desktop, atau pemutar Spotify/YouTube Music bawaan TAMANOTCH
    /// (semua pemutar bawaan terdaftar sebagai msedgewebview2, jadi dibedakan dari pemutar yang terakhir memutar).
    /// </summary>
    public static bool IsPreciseLyricSource(string? sessionId, InAppPlayer lastInAppPlayer)
    {
        if (string.IsNullOrWhiteSpace(sessionId)) return false;
        var id = sessionId.ToLowerInvariant();
        if (id == RadioSessionId) return false;
        if (id.Contains("msedgewebview2") || id.Contains("tamanotch") || id.Contains("notchmusic"))
            return lastInAppPlayer is InAppPlayer.Spotify or InAppPlayer.YouTubeMusic;
        return id.Contains("spotify");
    }

    /// <summary>Syarat lirik notch idle selain keadaan notch: lagu presisi yang sedang diputar dengan lirik bersinkron miliknya.</summary>
    public static bool CanShowLyricLine(bool enabled, TrackInfo? track, SongLyrics? lyrics, string? lyricsTrackKey,
        string? activeLyric, InAppPlayer lastInAppPlayer)
        => enabled
           && track is { IsPlaying: true, IsPositionUnknown: false }
           && lyrics is { IsSynced: true }
           && lyricsTrackKey == track.UniqueSongKey
           && !string.IsNullOrWhiteSpace(activeLyric)
           && IsPreciseLyricSource(track.SessionId, lastInAppPlayer);

    private void SetLastInAppPlayer(InAppPlayer player)
    {
        if (_lastInAppPlayer == player) return;
        _lastInAppPlayer = player;
        RefreshLyricNotch();
    }

    /// <summary>Terapkan sakelar Pengaturan (dipanggil sesudah jendela Pengaturan ditutup).</summary>
    public void SyncIdleLyricsWithSettings() => RefreshLyricNotch();

    private void RefreshLyricNotch()
    {
        bool show = ShowIdleEyes && !ShowAlertNotch && !ShowPrayerNotch && !ShowWellnessNotch
                    && CanShowLyricLine(Settings.IdleLyricsEnabled, CurrentTrack, CurrentLyrics, _lyricsTrackKey, ActiveLyric, _lastInAppPlayer);
        if (show == _showLyricNotch) return;
        _showLyricNotch = show;
        base.OnPropertyChanged(nameof(ShowLyricNotch));
        base.OnPropertyChanged(nameof(ShowEyesInIdle));
        base.OnPropertyChanged(nameof(LyricNotchTooltip));
    }

    private static readonly HashSet<string> LyricNotchInputs =
    [
        nameof(ShowIdleEyes), nameof(ShowComponentIcons), nameof(ShowCompactView),
        nameof(HasActiveBmkgNotification), nameof(HasActivePrayerNotification), nameof(HasActiveWellnessNotification),
        nameof(CurrentTrack), nameof(CurrentLyrics), nameof(ActiveLyric)
    ];
}
