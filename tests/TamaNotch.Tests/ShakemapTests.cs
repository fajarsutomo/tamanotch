using System;
using System.Threading.Tasks;
using System.Windows.Media;
using TamaNotch.Models;
using TamaNotch.Services.Bmkg;
using Xunit;

namespace TamaNotch.Tests;

public class ShakemapTests
{
    [Fact]
    public void Url_PointsAtTheStaticImageHost()
    {
        var quake = new BmkgEarthquakeItem { ShakemapFileName = " 20261231091657.mmi.jpg " };
        Assert.True(quake.HasShakemap);
        Assert.Equal("https://static.bmkg.go.id/20261231091657.mmi.jpg", quake.ShakemapUrl);
    }

    [Fact]
    public void WithoutAFileName_ThereIsNoUrl_AndThePanelStaysHidden()
    {
        Assert.Empty(new BmkgEarthquakeItem().ShakemapUrl);

        var vm = ViewModelTestFactory.CreateMain();
        vm.IsShowingShakemap = true;
        Assert.Null(vm.LatestEarthquake);
        Assert.False(vm.ShowShakemapPanel);
    }

    [Fact]
    public async Task Load_ShowsTheImage_AndDownloadsEachUrlOnce()
    {
        var vm = ViewModelTestFactory.CreateMain();
        var calls = 0;
        var image = new DrawingImage();
        vm.SetShakemapLoader(_ => { calls++; return Task.FromResult<ImageSource>(image); });

        await vm.LoadShakemapAsync("a");
        await vm.LoadShakemapAsync("a");

        Assert.Same(image, vm.ShakemapImage);
        Assert.False(vm.HasShakemapStatus);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task Load_ExplainsAFailure_AndRetriesOnlyAfterReopening()
    {
        var vm = ViewModelTestFactory.CreateMain();
        vm.SetShakemapLoader(_ => Task.FromException<ImageSource>(new InvalidOperationException("403")));
        await vm.LoadShakemapAsync("a");
        Assert.Null(vm.ShakemapImage);
        Assert.True(vm.HasShakemapStatus);

        vm.SetShakemapLoader(_ => Task.FromResult<ImageSource>(new DrawingImage()));
        await vm.LoadShakemapAsync("a");
        Assert.Null(vm.ShakemapImage);

        vm.IsShakemapOnScreen = true;
        vm.IsShakemapOnScreen = false;
        await vm.LoadShakemapAsync("a");
        Assert.NotNull(vm.ShakemapImage);
        Assert.False(vm.HasShakemapStatus);
    }

    [Theory]
    [InlineData("[612,718]", 612, 718)]
    [InlineData("null", 0, 0)]
    [InlineData("[0,0]", 0, 0)]
    [InlineData("[612,99999]", 0, 0)]
    public void ImageSize_IsReadOnlyFromAPlausibleImage(string json, int width, int height)
    {
        var size = ShakemapCapture.ParseImageSize(json);
        Assert.Equal(width, size?.Width ?? 0);
        Assert.Equal(height, size?.Height ?? 0);
    }
}
