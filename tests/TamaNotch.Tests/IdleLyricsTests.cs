using TamaNotch.Models;
using TamaNotch.ViewModels;
using Xunit;

namespace TamaNotch.Tests;

public class IdleLyricsTests
{
    [Theory]
    [InlineData("Spotify.exe", InAppPlayer.None, true)]
    [InlineData("SpotifyAB.SpotifyMusic_zpdnekdrzrea0!Spotify", InAppPlayer.None, true)]
    [InlineData("msedgewebview2.exe", InAppPlayer.Spotify, true)]
    [InlineData("msedgewebview2.exe", InAppPlayer.YouTubeMusic, true)]
    [InlineData("msedgewebview2.exe", InAppPlayer.Other, false)]
    [InlineData("msedgewebview2.exe", InAppPlayer.None, false)]
    [InlineData("chrome.exe", InAppPlayer.YouTubeMusic, false)]
    [InlineData("MSEdge", InAppPlayer.Spotify, false)]
    [InlineData(MainViewModel.RadioSessionId, InAppPlayer.Spotify, false)]
    [InlineData("", InAppPlayer.Spotify, false)]
    public void IsPreciseLyricSource_OnlySpotifyAndInAppYouTubeMusic(string sessionId, InAppPlayer last, bool expected)
    {
        Assert.Equal(expected, MainViewModel.IsPreciseLyricSource(sessionId, last));
    }

    private static TrackInfo Track(bool playing = true, bool positionUnknown = false, string session = "Spotify.exe")
        => new() { Title = "Sound Of Rain", Artist = "LANY", IsPlaying = playing, IsPositionUnknown = positionUnknown, SessionId = session };

    private static SongLyrics Synced(bool synced = true) => new()
    {
        IsSynced = synced,
        Lines = [new LyricLine(TimeSpan.FromSeconds(5), "Baris satu")]
    };

    [Fact]
    public void CanShowLyricLine_PlayingSyncedSpotifyTrack_Shows()
    {
        var track = Track();
        Assert.True(MainViewModel.CanShowLyricLine(true, track, Synced(), track.UniqueSongKey, "Baris satu", InAppPlayer.None));
    }

    [Fact]
    public void CanShowLyricLine_RejectsEachMissingCondition()
    {
        var track = Track();
        var key = track.UniqueSongKey;
        Assert.False(MainViewModel.CanShowLyricLine(false, track, Synced(), key, "Baris satu", InAppPlayer.None));          // sakelar mati
        Assert.False(MainViewModel.CanShowLyricLine(true, Track(playing: false), Synced(), key, "Baris satu", InAppPlayer.None)); // dijeda
        Assert.False(MainViewModel.CanShowLyricLine(true, Track(positionUnknown: true), Synced(), key, "Baris satu", InAppPlayer.None));
        Assert.False(MainViewModel.CanShowLyricLine(true, track, Synced(synced: false), key, "Baris satu", InAppPlayer.None)); // tidak bersinkron
        Assert.False(MainViewModel.CanShowLyricLine(true, track, null, key, "Baris satu", InAppPlayer.None));
        Assert.False(MainViewModel.CanShowLyricLine(true, track, Synced(), "lagu-lain", "Baris satu", InAppPlayer.None));     // lirik lagu sebelumnya
        Assert.False(MainViewModel.CanShowLyricLine(true, track, Synced(), key, " ", InAppPlayer.None));
        Assert.False(MainViewModel.CanShowLyricLine(true, Track(session: "chrome.exe"), Synced(), key, "Baris satu", InAppPlayer.None));
        Assert.False(MainViewModel.CanShowLyricLine(true, null, Synced(), key, "Baris satu", InAppPlayer.None));
    }
}
