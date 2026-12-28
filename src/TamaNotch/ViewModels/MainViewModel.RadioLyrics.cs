using TamaNotch.Models;
using TamaNotch.Services.Radio;

namespace TamaNotch.ViewModels;

/// <summary>
/// Jembatan radio ke lirik: pendengar metadata terpisah membaca judul lagu stasiun (StreamTitle) dan meneruskannya
/// ke alur lirik yang sama dengan musik. Musik lain yang sedang diputar (Spotify, YouTube Music, ...) tetap menang.
/// </summary>
public partial class MainViewModel
{
    public const string RadioSessionId = "tamanotch-radio";

    private RadioMetadataListener? _radioMetadataListener;
    private TrackInfo? _radioTrack;
    private bool _radioTitleIsMidSong;

    /// <summary>Lirik sedang menampilkan lagu dari radio.</summary>
    public bool IsShowingRadioLyrics => _radioTrack != null && ReferenceEquals(CurrentTrack, _radioTrack);

    /// <summary>
    /// Dengarkan judul hanya saat radio memutar (atau menyambung) stasiun non-Religi dan fitur aktif.
    /// Stasiun Religi menyiarkan murottal, dzikir, dan sholawat yang tidak punya lirik di LRCLIB.
    /// </summary>
    public static bool ShouldListenToRadio(RadioStation? station, RadioPlaybackState state, string? streamUrl, bool enabled)
        => enabled
           && station != null
           && state is RadioPlaybackState.Playing or RadioPlaybackState.Buffering
           && !string.IsNullOrWhiteSpace(streamUrl)
           && !string.Equals(station.Category, "Religi", StringComparison.OrdinalIgnoreCase);

    /// <summary>Terapkan sakelar Pengaturan saat radio sedang diputar (dipanggil sesudah jendela Pengaturan ditutup).</summary>
    public void SyncRadioLyricsWithSettings() => UpdateRadioMetadataListener();

    private void UpdateRadioMetadataListener()
    {
        var url = _radioService.CurrentStreamUrl;
        if (!ShouldListenToRadio(_radioService.CurrentStation, _radioService.PlaybackState, url, Settings.RadioLyricsEnabled))
        {
            _radioMetadataListener?.Stop();
            ReleaseRadioTrack();
            return;
        }

        if (_radioMetadataListener == null)
        {
            _radioMetadataListener = new RadioMetadataListener();
            _radioMetadataListener.Connected += () => RunOnUi(() => _radioTitleIsMidSong = true);
            _radioMetadataListener.StreamTitleChanged += raw => RunOnUi(() => OnRadioStreamTitle(raw));
        }

        if (!string.Equals(_radioMetadataListener.Url, url, StringComparison.OrdinalIgnoreCase))
        {
            ReleaseRadioTrack();
            _radioMetadataListener.Start(url!);
        }
    }

    public void OnRadioStreamTitle(string rawTitle)
    {
        if (!Settings.RadioLyricsEnabled)
        {
            _radioMetadataListener?.Stop();
            ReleaseRadioTrack();
            return;
        }

        // Judul pertama sesudah tersambung sudah berjalan di tengah lagu: posisi tidak diketahui.
        bool midSong = _radioTitleIsMidSong;
        _radioTitleIsMidSong = false;

        var station = _radioService.CurrentStation;
        if (!RadioSongParser.TryParse(rawTitle, station?.Name, out var artist, out var title))
        {
            // Iklan, slogan, atau nama stasiun: lagu sebelumnya sudah selesai.
            ReleaseRadioTrack();
            return;
        }

        if (IsOtherMusicPlaying()) return;

        _radioTrack = new TrackInfo
        {
            Title = title,
            Artist = artist,
            IsPlaying = true,
            SessionId = RadioSessionId,
            SourceAppId = $"Radio: {station?.Name}",
            IsPositionUnknown = midSong
        };
        OnTrackChanged(this, _radioTrack);
    }

    private bool IsOtherMusicPlaying()
        => _mediaService.CurrentTrack is { IsPlaying: true } track && track.SessionId != RadioSessionId;

    /// <summary>Lepas lagu radio dari lirik dan kembalikan ke sesi musik Windows (bila ada).</summary>
    private void ReleaseRadioTrack()
    {
        if (_radioTrack == null) return;
        bool showing = IsShowingRadioLyrics;
        _radioTrack = null;
        if (showing) OnTrackChanged(this, _mediaService.CurrentTrack);
    }

    /// <summary>Sesi musik Windows berubah. Selama lirik radio tampil, hanya musik yang benar-benar diputar yang mengambil alih.</summary>
    private void OnMediaTrackChanged(object? sender, TrackInfo? track)
    {
        if (_radioTrack != null)
        {
            if (track?.IsPlaying != true) return;
            _radioTrack = null;
        }
        OnTrackChanged(sender, track);
    }

    /// <summary>Posisi dari sesi musik Windows tidak berlaku untuk lagu radio.</summary>
    private void OnMediaTimelineUpdated(object? sender, TimeSpan position)
    {
        if (IsShowingRadioLyrics) return;
        OnTimelineUpdated(sender, position);
    }

    private static void RunOnUi(Action action)
    {
        var dispatcher = System.Windows.Application.Current?.Dispatcher;
        if (dispatcher != null && !dispatcher.CheckAccess()) dispatcher.BeginInvoke(action);
        else action();
    }
}
