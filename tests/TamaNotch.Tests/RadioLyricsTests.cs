using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using TamaNotch.Models;
using TamaNotch.Services.Lyrics;
using TamaNotch.Services.Media;
using TamaNotch.Services.Radio;
using TamaNotch.ViewModels;
using Xunit;

#pragma warning disable CS0067

namespace TamaNotch.Tests;

public class RadioLyricsTests
{
    // ---- Metadata ICY ----

    [Theory]
    [InlineData("StreamTitle='MIKA - LOVE TODAY';", "MIKA - LOVE TODAY")]
    [InlineData("StreamTitle='Rick Braun - Playin` Around ';StreamUrl='';StreamArtwork='';", "Rick Braun - Playin` Around")]
    [InlineData("StreamTitle='Abdulrahman Alsudaes - An-Nisa'';StreamNext='Abdulrahman Alsudaes - Al-Ma'idah';", "Abdulrahman Alsudaes - An-Nisa'")]
    [InlineData("StreamTitle='Mishary Alafasi - 'Abasa';StreamNext='Mishary Alafasi - At-Takwir';", "Mishary Alafasi - 'Abasa")]
    [InlineData("StreamTitle='';", "")]
    [InlineData("StreamTitle='No Closing Semicolon'", "No Closing Semicolon")]
    [InlineData("StreamTitle='Padded - Block';\0\0\0\0", "Padded - Block")]
    public void ParseStreamTitle_HandlesRealServerFormats(string block, string expected)
        => Assert.Equal(expected, IcyMetadata.ParseStreamTitle(block));

    [Fact]
    public void ParseStreamTitle_ReturnsNull_WhenBlockHasNoTitle()
        => Assert.Null(IcyMetadata.ParseStreamTitle("StreamUrl='http://example.com';"));

    [Fact]
    public void Decode_FallsBackToLatin1_ForInvalidUtf8()
    {
        var latin1 = Encoding.Latin1.GetBytes("StreamTitle='Beyoncé - Halo';");
        Assert.Equal("StreamTitle='Beyoncé - Halo';", IcyMetadata.Decode(latin1, latin1.Length));

        var utf8 = Encoding.UTF8.GetBytes("StreamTitle='ヒデとロザンナ - 愛は傷つきやすく';");
        Assert.Equal("StreamTitle='ヒデとロザンナ - 愛は傷つきやすく';", IcyMetadata.Decode(utf8, utf8.Length));
    }

    private static byte[] MetaBlock(string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        int padded = (bytes.Length + 15) / 16 * 16;
        var block = new byte[1 + padded];
        block[0] = (byte)(padded / 16);
        bytes.CopyTo(block, 1);
        return block;
    }

    [Fact]
    public async Task ReadAsync_SkipsAudio_AndReportsEachTitleBlock()
    {
        const int metaInt = 32;
        var audio = new byte[metaInt];
        new Random(1).NextBytes(audio);

        using var ms = new MemoryStream();
        ms.Write(audio); ms.Write(MetaBlock("StreamTitle='A - One';"));
        ms.Write(audio); ms.WriteByte(0); // blok kosong: judul tidak berubah
        ms.Write(audio); ms.Write(MetaBlock("StreamTitle='B - Two';StreamUrl='';"));
        ms.Write(audio.AsSpan(0, 10)); // aliran putus di tengah audio
        ms.Position = 0;

        var titles = new List<string>();
        await IcyMetadata.ReadAsync(ms, metaInt, titles.Add, CancellationToken.None);

        Assert.Equal(new[] { "A - One", "B - Two" }, titles);
    }

    // ---- Judul lagu dari StreamTitle (sampel nyata stasiun bawaan) ----

    [Theory]
    [InlineData("MIKA - LOVE TODAY", "Hard Rock FM 87.6", "MIKA", "LOVE TODAY")]
    [InlineData("NPD - SEMPURNANYA AKU", "I-Radio FM 89.6", "NPD", "SEMPURNANYA AKU")]
    [InlineData("Now Playing: Bondan Prakoso & Fade2Black - Ya Sudahlah", "Sonora FM 92.0", "Bondan Prakoso & Fade2Black", "Ya Sudahlah")]
    [InlineData("YANG YO SEOP - Fade Away ", "K-Pop Hits Radio", "YANG YO SEOP", "Fade Away")]
    [InlineData("ヒデとロザンナ - 愛は傷つきやすく", "Asia DREAM J-Pop & Anime", "ヒデとロザンナ", "愛は傷つきやすく")]
    [InlineData("\"sitting circle\" - Lara Somogyi -", "Classical Orchestral FM", "sitting circle", "Lara Somogyi")]
    public void SongParser_ExtractsArtistAndTitle(string raw, string station, string artist, string title)
    {
        Assert.True(RadioSongParser.TryParse(raw, station, out var a, out var t));
        Assert.Equal(artist, a);
        Assert.Equal(title, t);
    }

    [Theory]
    [InlineData("PRAMBORS.LIVE - INDONESIAN NO.1 HIT MUSIC STATION", "Prambors FM 102.2")]
    [InlineData("AD", "Delta FM 99.1")]
    [InlineData("SSFM Audio Streaming", "Suara Surabaya 100 FM")]
    [InlineData("Now Playing info goes here", "RRI Pro 2 Nasional")]
    [InlineData("BBC World Service Online", "BBC World Service")]
    [InlineData("Dzikir Sore (New)", "Radio Rodja 756 AM")]
    [InlineData("", "Elshinta News 90.0 FM")]
    [InlineData("Radio Station - Live Stream", "Any FM")]
    public void SongParser_RejectsAdsSlogansAndStationNames(string raw, string station)
        => Assert.False(RadioSongParser.TryParse(raw, station, out _, out _));

    // ---- Kapan pendengar berjalan ----

    private static RadioStation Station(string category = "Indonesia") => new() { Id = "x", Name = "Hard Rock FM 87.6", Category = category, StreamUrl = "http://s" };

    [Fact]
    public void ShouldListen_OnlyWhilePlayingNonReligiStation_AndEnabled()
    {
        Assert.True(MainViewModel.ShouldListenToRadio(Station(), RadioPlaybackState.Playing, "http://s", true));
        Assert.True(MainViewModel.ShouldListenToRadio(Station(), RadioPlaybackState.Buffering, "http://s", true));
        Assert.False(MainViewModel.ShouldListenToRadio(Station(), RadioPlaybackState.Paused, "http://s", true));
        Assert.False(MainViewModel.ShouldListenToRadio(Station(), RadioPlaybackState.Stopped, "http://s", true));
        Assert.False(MainViewModel.ShouldListenToRadio(Station(), RadioPlaybackState.Playing, null, true));
        Assert.False(MainViewModel.ShouldListenToRadio(Station(), RadioPlaybackState.Playing, "http://s", false));
        Assert.False(MainViewModel.ShouldListenToRadio(Station("Religi"), RadioPlaybackState.Playing, "http://s", true));
        Assert.False(MainViewModel.ShouldListenToRadio(null, RadioPlaybackState.Playing, "http://s", true));
    }

    // ---- Jembatan ke lirik ----

    private sealed class FakeMedia : IMediaSessionService
    {
        public event EventHandler<TrackInfo?>? TrackChanged;
        public event EventHandler<TimeSpan>? TimelineUpdated;
        public event EventHandler<IReadOnlyList<MediaSessionInfo>>? SessionsChanged;
        public event EventHandler? PlaybackStartedOnSpotify;
        public event EventHandler? PlaybackStartedOnYouTubeMusic;
        public TrackInfo? CurrentTrack { get; set; }
        public IReadOnlyList<MediaSessionInfo> AvailableSessions => new List<MediaSessionInfo>();
        public string? SelectedSessionId => null;
        public Task InitializeAsync() => Task.CompletedTask;
        public void SelectSession(string sessionId) { }
        public Task TogglePlayPauseAsync() => Task.CompletedTask;
        public Task PauseAsync() => Task.CompletedTask;
        public Task PreviousAsync() => Task.CompletedTask;
        public Task NextAsync() => Task.CompletedTask;
        public Task SeekAsync(TimeSpan position) => Task.CompletedTask;
        public Task PauseSessionByKeywordAsync(string keyword) => Task.CompletedTask;
        public void Dispose() { }

        public void RaiseTrack(TrackInfo? track) { CurrentTrack = track; TrackChanged?.Invoke(this, track); }
        public void RaiseTimeline(TimeSpan position) => TimelineUpdated?.Invoke(this, position);
    }

    private sealed class FakeLyrics : ILyricsService
    {
        public Task<SongLyrics> GetLyricsAsync(string title, string artist, string album, TimeSpan duration, CancellationToken cancellationToken = default)
            => Task.FromResult(new SongLyrics());
        public Task<List<LrcLibSearchResult>> SearchCandidatesAsync(string query, CancellationToken cancellationToken = default)
            => Task.FromResult(new List<LrcLibSearchResult>());
        public SongLyrics LoadFromLocalFile(string filePath) => new();
    }

    private static (MainViewModel vm, FakeMedia media, ViewModelTestFactory.MemorySettings settings) CreateVm()
    {
        var media = new FakeMedia();
        var settings = new ViewModelTestFactory.MemorySettings();
        settings.CurrentSettings.AutoSearchLyrics = false; // tanpa panggilan jaringan
        var vm = new MainViewModel(media, new FakeLyrics(), settings,
            airQualityService: new ViewModelTestFactory.StubAirQuality(),
            claudeUsageService: new ViewModelTestFactory.StubClaudeUsage(),
            welcomeBackService: new ViewModelTestFactory.StubWelcomeBack());
        return (vm, media, settings);
    }

    [Fact]
    public void RadioTitle_BecomesTheLyricsTrack_AndAdReleasesIt()
    {
        var (vm, _, _) = CreateVm();

        vm.OnRadioStreamTitle("MIKA - LOVE TODAY");

        Assert.True(vm.IsShowingRadioLyrics);
        Assert.Equal("LOVE TODAY", vm.CurrentTrack!.Title);
        Assert.Equal("MIKA", vm.CurrentTrack.Artist);
        Assert.Equal(MainViewModel.RadioSessionId, vm.CurrentTrack.SessionId);
        Assert.StartsWith("Radio", vm.CurrentTrack.SourceAppId);
        Assert.False(vm.CurrentTrack.IsPositionUnknown);

        vm.OnRadioStreamTitle("AD");

        Assert.False(vm.IsShowingRadioLyrics);
        Assert.Null(vm.CurrentTrack);
    }

    [Fact]
    public void RadioTitle_IsIgnored_WhenDisabled_OrOtherMusicIsPlaying()
    {
        var (vm, media, settings) = CreateVm();
        settings.CurrentSettings.RadioLyricsEnabled = false;
        vm.OnRadioStreamTitle("MIKA - LOVE TODAY");
        Assert.Null(vm.CurrentTrack);

        settings.CurrentSettings.RadioLyricsEnabled = true;
        media.RaiseTrack(new TrackInfo { Title = "Spotify Song", Artist = "X", IsPlaying = true, SessionId = "spotify" });
        vm.OnRadioStreamTitle("MIKA - LOVE TODAY");
        Assert.Equal("Spotify Song", vm.CurrentTrack!.Title);
        Assert.False(vm.IsShowingRadioLyrics);
    }

    [Fact]
    public void MediaSession_OnlyTakesOverRadioLyrics_WhenActuallyPlaying()
    {
        var (vm, media, _) = CreateVm();
        vm.OnRadioStreamTitle("MIKA - LOVE TODAY");

        // Sesi browser yang dijeda memperbarui metadata/posisi: lirik radio tetap.
        media.RaiseTrack(new TrackInfo { Title = "Paused Video", Artist = "Y", IsPlaying = false, SessionId = "edge" });
        media.RaiseTimeline(TimeSpan.FromMinutes(3));
        Assert.True(vm.IsShowingRadioLyrics);
        Assert.True(vm.CurrentPositionSeconds < 60);

        media.RaiseTrack(new TrackInfo { Title = "Spotify Song", Artist = "X", IsPlaying = true, SessionId = "spotify" });
        Assert.False(vm.IsShowingRadioLyrics);
        Assert.Equal("Spotify Song", vm.CurrentTrack!.Title);
    }

    [Fact]
    public void PlainTextOf_BuildsTextFromSyncedLines_WhenNoPlainLyrics()
    {
        var synced = new SongLyrics
        {
            IsSynced = true,
            Lines = { new LyricLine(TimeSpan.Zero, "Baris satu"), new LyricLine(TimeSpan.FromSeconds(5), ""), new LyricLine(TimeSpan.FromSeconds(9), "Baris dua") }
        };
        Assert.Equal("Baris satu\nBaris dua", MainViewModel.PlainTextOf(synced));

        var plain = new SongLyrics { PlainLyrics = "Teks polos" };
        Assert.Equal("Teks polos", MainViewModel.PlainTextOf(plain));
    }
}
