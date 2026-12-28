using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using TamaNotch.Helpers;

namespace TamaNotch.Services.Radio;

/// <summary>
/// Membaca metadata ICY (Shoutcast/Icecast) dari aliran radio: setiap <c>icy-metaint</c> byte audio diikuti
/// satu byte panjang (x16) lalu blok teks seperti <c>StreamTitle='Artis - Judul';</c>.
/// </summary>
public static class IcyMetadata
{
    private static readonly Regex StreamTitleRegex = new(
        @"StreamTitle='(?<t>.*?)';(?=\s*(Stream\w*=|$))", RegexOptions.Singleline | RegexOptions.CultureInvariant);

    /// <summary>Isi StreamTitle dari satu blok metadata; null bila blok tidak memuatnya.</summary>
    public static string? ParseStreamTitle(string block)
    {
        if (string.IsNullOrEmpty(block)) return null;
        block = block.TrimEnd('\0', ' ');
        var m = StreamTitleRegex.Match(block);
        if (m.Success) return m.Groups["t"].Value.Trim();

        // Blok tanpa penutup ';' (beberapa server): ambil sampai kutip terakhir.
        const string key = "StreamTitle='";
        int start = block.IndexOf(key, StringComparison.Ordinal);
        if (start < 0) return null;
        start += key.Length;
        int end = block.LastIndexOf('\'');
        return end > start ? block[start..end].Trim() : block[start..].Trim();
    }

    /// <summary>UTF-8 bila valid; selain itu Latin-1 (server lama sering mengirim ISO-8859-1).</summary>
    public static string Decode(byte[] bytes, int count)
    {
        try
        {
            return new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(bytes, 0, count);
        }
        catch (DecoderFallbackException)
        {
            return Encoding.Latin1.GetString(bytes, 0, count);
        }
    }

    /// <summary>
    /// Baca aliran sampai habis atau dibatalkan: lewati audio, laporkan setiap StreamTitle yang ditemukan.
    /// Blok kosong (panjang 0) berarti judul tidak berubah dan tidak dilaporkan.
    /// </summary>
    public static async Task ReadAsync(Stream stream, int metaInt, Action<string> onStreamTitle, CancellationToken cancellationToken)
    {
        if (metaInt <= 0) throw new ArgumentOutOfRangeException(nameof(metaInt));
        var skip = new byte[Math.Min(metaInt, 16 * 1024)];
        var meta = new byte[255 * 16];
        var one = new byte[1];

        while (!cancellationToken.IsCancellationRequested)
        {
            int remaining = metaInt;
            while (remaining > 0)
            {
                int n = await stream.ReadAsync(skip.AsMemory(0, Math.Min(remaining, skip.Length)), cancellationToken);
                if (n <= 0) return;
                remaining -= n;
            }

            if (await stream.ReadAsync(one.AsMemory(0, 1), cancellationToken) <= 0) return;
            int length = one[0] * 16;
            if (length == 0) continue;

            int read = 0;
            while (read < length)
            {
                int n = await stream.ReadAsync(meta.AsMemory(read, length - read), cancellationToken);
                if (n <= 0) return;
                read += n;
            }

            var title = ParseStreamTitle(Decode(meta, length));
            if (title != null) onStreamTitle(title);
        }
    }
}

/// <summary>Ubah StreamTitle mentah menjadi artis dan judul lagu; tolak iklan, slogan, dan nama stasiun.</summary>
public static class RadioSongParser
{
    private static readonly string[] Prefixes = { "now playing:", "now playing -", "now playing", "np:", "sedang diputar:", "on air:", "playing:" };

    private static readonly string[] Junk =
    {
        "now playing info", "audio streaming", "streaming", "advert", "commercial", "iklan", "jingle",
        "station id", "live stream", "on air", "unknown", "untitled"
    };

    public static bool TryParse(string? streamTitle, string? stationName, out string artist, out string title)
    {
        artist = string.Empty;
        title = string.Empty;
        if (string.IsNullOrWhiteSpace(streamTitle)) return false;

        var text = streamTitle.Trim();
        foreach (var p in Prefixes)
        {
            if (text.StartsWith(p, StringComparison.OrdinalIgnoreCase))
            {
                text = text[p.Length..].Trim();
                break;
            }
        }

        int sep = text.IndexOf(" - ", StringComparison.Ordinal);
        if (sep <= 0) return false;

        artist = Clean(text[..sep]);
        title = Clean(text[(sep + 3)..]);
        if (artist.Length < 2 || title.Length < 2 || IsJunk(artist) || IsJunk(title) || IsStation(artist, stationName) || IsStation(title, stationName))
        {
            artist = title = string.Empty;
            return false;
        }
        return true;
    }

    private static string Clean(string s) => s.Trim().Trim('-', '"', '\'', '`', ' ').Trim();

    private static bool IsJunk(string s)
    {
        if (s.Equals("ad", StringComparison.OrdinalIgnoreCase) || s.Equals("ads", StringComparison.OrdinalIgnoreCase)) return true;
        return Junk.Any(j => s.Contains(j, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Kata pertama nama stasiun (mis. "Prambors" dari "Prambors FM 102.2") muncul di artis/judul = slogan stasiun.</summary>
    private static bool IsStation(string s, string? stationName)
    {
        if (string.IsNullOrWhiteSpace(stationName)) return false;
        var first = stationName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        return first is { Length: >= 4 } && s.Contains(first, StringComparison.OrdinalIgnoreCase);
    }
}

/// <summary>
/// Koneksi kedua ke aliran radio yang hanya membaca judul lagu (audio dibuang). Pemutar radio tidak disentuh;
/// biayanya data tambahan sebesar bitrate stasiun selama berjalan.
/// </summary>
public sealed class RadioMetadataListener : IDisposable
{
    private static readonly TimeSpan[] RetryDelays = { TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(30) };

    private readonly HttpClient _httpClient;
    private readonly bool _ownsClient;
    private readonly object _lock = new();
    private CancellationTokenSource? _cts;
    private string? _lastTitle;

    /// <summary>Judul mentah berubah (dipanggil dari thread latar).</summary>
    public event Action<string>? StreamTitleChanged;

    /// <summary>Koneksi baru tersambung; judul pertama sesudahnya sudah berjalan di tengah lagu.</summary>
    public event Action? Connected;

    public string? Url { get; private set; }

    public RadioMetadataListener(HttpClient? httpClient = null)
    {
        _ownsClient = httpClient == null;
        _httpClient = httpClient ?? new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        if (_ownsClient) _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd(AppVersion.UserAgentToken);
    }

    public void Start(string url)
    {
        lock (_lock)
        {
            if (_cts != null && string.Equals(Url, url, StringComparison.OrdinalIgnoreCase)) return;
            StopUnlocked();
            Url = url;
            _lastTitle = null;
            var cts = new CancellationTokenSource();
            _cts = cts;
            _ = Task.Run(() => RunAsync(url, cts.Token));
        }
    }

    public void Stop()
    {
        lock (_lock) StopUnlocked();
    }

    private void StopUnlocked()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
        Url = null;
    }

    private async Task RunAsync(string url, CancellationToken token)
    {
        int failures = 0;
        while (!token.IsCancellationRequested)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, url);
                request.Headers.Add("Icy-MetaData", "1");
                using var connectCts = CancellationTokenSource.CreateLinkedTokenSource(token);
                connectCts.CancelAfter(TimeSpan.FromSeconds(10));
                using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, connectCts.Token);
                response.EnsureSuccessStatusCode();

                // Tanpa icy-metaint stasiun tidak mengirim judul: berhenti, jangan buang data.
                if (!TryGetMetaInt(response, out int metaInt)) return;

                failures = 0;
                Connected?.Invoke();
                await using var stream = await response.Content.ReadAsStreamAsync(token);
                await IcyMetadata.ReadAsync(stream, metaInt, OnTitle, token);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                return;
            }
            catch
            {
                // Putus atau gagal sambung: coba lagi dengan jeda bertahap.
            }

            if (failures >= RetryDelays.Length) return;
            try { await Task.Delay(RetryDelays[failures++], token); }
            catch (OperationCanceledException) { return; }
        }

        void OnTitle(string title)
        {
            if (token.IsCancellationRequested || title == _lastTitle) return;
            _lastTitle = title;
            StreamTitleChanged?.Invoke(title);
        }
    }

    private static bool TryGetMetaInt(HttpResponseMessage response, out int metaInt)
    {
        metaInt = 0;
        foreach (var header in new[] { response.Headers.TryGetValues("icy-metaint", out var a) ? a : null,
                                       response.Content.Headers.TryGetValues("icy-metaint", out var b) ? b : null })
        {
            var value = header?.FirstOrDefault();
            if (value != null && int.TryParse(value.Trim(), out metaInt) && metaInt > 0) return true;
        }
        return false;
    }

    public void Dispose()
    {
        Stop();
        if (_ownsClient) _httpClient.Dispose();
    }
}
