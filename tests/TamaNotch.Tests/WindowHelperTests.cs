using TamaNotch.Helpers;
using Xunit;

namespace TamaNotch.Tests;

public class WindowHelperTests
{
    [Fact]
    public void CalculateLeft_ZeroOffset_CentersWindow()
    {
        Assert.Equal(710, WindowHelper.CalculateLeft(0, 1920, 500, 0));
    }

    [Theory]
    [InlineData(10, 902)]    // 710 + 10% dari 1920
    [InlineData(-10, 518)]   // 710 - 10% dari 1920
    public void CalculateLeft_Offset_ShiftsByPercentOfScreenWidth(double percent, double expected)
    {
        Assert.Equal(expected, WindowHelper.CalculateLeft(0, 1920, 500, percent), 3);
    }

    [Theory]
    [InlineData(50)]
    [InlineData(100)]
    public void CalculateLeft_LargeOffset_StaysInsideScreen(double percent)
    {
        double left = WindowHelper.CalculateLeft(0, 1920, 500, percent);
        Assert.Equal(1420, left);
        Assert.True(left + 500 <= 1920);
    }

    [Fact]
    public void CalculateLeft_NegativeExtreme_StopsAtScreenEdge()
    {
        Assert.Equal(0, WindowHelper.CalculateLeft(0, 1920, 500, -80));
    }

    [Fact]
    public void CalculateLeft_SecondMonitor_RespectsScreenOrigin()
    {
        Assert.Equal(1920 + 710, WindowHelper.CalculateLeft(1920, 1920, 500, 0));
    }

    [Fact]
    public void CalculateLeft_WindowWiderThanScreen_PinsToLeftEdge()
    {
        Assert.Equal(0, WindowHelper.CalculateLeft(0, 800, 1000, 20));
    }

    // Area kerja 1536x816 (1920x1080 pada skala 125%, taskbar 48 px); bilah mini 360x60, mode penuh 410x600.
    private static readonly System.Windows.Rect Area = new(0, 0, 1536, 816);
    private static readonly System.Windows.Size Mini = new(360, 60);
    private static readonly System.Windows.Size Full = new(410, 600);

    [Fact]
    public void PlaceExpanded_RoomRightAndBelow_OpensFromAnchor()
    {
        var p = WindowHelper.PlaceExpanded(Area, new System.Windows.Point(100, 80), Mini, Full);
        Assert.Equal(new System.Windows.Point(100, 80), p);
    }

    [Fact]
    public void PlaceExpanded_NearRightEdge_GrowsLeftKeepingRightEdge()
    {
        // Mini menempel kanan (1176 + 360 = 1536): mode penuh melebar ke kiri, tepi kanannya tetap 1536, Y tidak berubah.
        var p = WindowHelper.PlaceExpanded(Area, new System.Windows.Point(1176, 80), Mini, Full);
        Assert.Equal(1126, p.X);
        Assert.Equal(80, p.Y);
    }

    [Fact]
    public void PlaceExpanded_NearBottom_OpensUpwardKeepingBottomEdge()
    {
        // Mini di Y 700 (bawah 760): mode penuh membuka ke atas, tepi bawahnya sejajar bilah mini (760), X tidak berubah.
        var p = WindowHelper.PlaceExpanded(Area, new System.Windows.Point(100, 700), Mini, Full);
        Assert.Equal(100, p.X);
        Assert.Equal(160, p.Y);
    }

    [Fact]
    public void PlaceExpanded_NoRoomEitherWay_StaysInsideWorkArea()
    {
        // Mini di tengah-bawah layar pendek: ke atas pun tidak muat penuh, maka dijepit ke tepi atas area kerja.
        var small = new System.Windows.Rect(0, 0, 1536, 500);
        var p = WindowHelper.PlaceExpanded(small, new System.Windows.Point(100, 300), Mini, Full);
        Assert.Equal(0, p.Y);
    }

    [Fact]
    public void PlaceExpanded_SecondMonitorWithNegativeOrigin_UsesThatArea()
    {
        var left = new System.Windows.Rect(-1536, 0, 1536, 816);
        var p = WindowHelper.PlaceExpanded(left, new System.Windows.Point(-360, 700), Mini, Full);
        Assert.Equal(-410, p.X);   // tepi kanan tetap di 0 (batas kanan monitor kiri)
        Assert.Equal(160, p.Y);
    }

    [Theory]
    [InlineData(1300, 410, 0, 1536, 1126)]   // keluar kanan: digeser secukupnya, bukan ke tengah
    [InlineData(-50, 410, 0, 1536, 0)]       // keluar kiri
    [InlineData(500, 410, 0, 1536, 500)]     // sudah di dalam: tidak berubah
    public void ClampToArea_ShiftsOnlyAsFarAsNeeded(double pos, double size, double min, double max, double expected)
    {
        Assert.Equal(expected, WindowHelper.ClampToArea(pos, size, min, max));
    }
}
