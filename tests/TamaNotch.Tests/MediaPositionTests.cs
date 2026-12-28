using TamaNotch.Services.Media;
using Xunit;

namespace TamaNotch.Tests;

public class MediaPositionTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 22, 15, 33, 14, TimeSpan.FromHours(7));
    private static readonly TimeSpan End = TimeSpan.FromSeconds(194);

    [Fact]
    public void Playing_StalePosition_AddsTimeSinceLastUpdate()
    {
        // Sampel nyata WebView2: posisi 0:00 dicatat 15:30:20, lagu tetap berjalan.
        var pos = WindowsMediaSessionService.EstimateLivePosition(
            TimeSpan.Zero, Now.AddSeconds(-174), Now, isPlaying: true, playbackRate: 1.0, End);
        Assert.Equal(174, pos.TotalSeconds, 3);
    }

    [Fact]
    public void Paused_KeepsReportedPosition()
    {
        var pos = WindowsMediaSessionService.EstimateLivePosition(
            TimeSpan.FromSeconds(30), Now.AddSeconds(-120), Now, isPlaying: false, playbackRate: 1.0, End);
        Assert.Equal(30, pos.TotalSeconds, 3);
    }

    [Fact]
    public void Estimate_IsClampedToSongLength()
    {
        var pos = WindowsMediaSessionService.EstimateLivePosition(
            TimeSpan.FromSeconds(100), Now.AddMinutes(-10), Now, isPlaying: true, playbackRate: 1.0, End);
        Assert.Equal(End, pos);
    }

    [Fact]
    public void PlaybackRate_ScalesElapsedTime()
    {
        var pos = WindowsMediaSessionService.EstimateLivePosition(
            TimeSpan.FromSeconds(10), Now.AddSeconds(-20), Now, isPlaying: true, playbackRate: 1.5, End);
        Assert.Equal(40, pos.TotalSeconds, 3);
    }

    [Fact]
    public void MissingOrFutureTimestamp_KeepsReportedPosition()
    {
        Assert.Equal(TimeSpan.FromSeconds(12), WindowsMediaSessionService.EstimateLivePosition(
            TimeSpan.FromSeconds(12), default, Now, true, 1.0, End));
        Assert.Equal(TimeSpan.FromSeconds(12), WindowsMediaSessionService.EstimateLivePosition(
            TimeSpan.FromSeconds(12), Now.AddSeconds(5), Now, true, 1.0, End));
    }
}
