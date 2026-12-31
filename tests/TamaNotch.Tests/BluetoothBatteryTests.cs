using System;
using System.Linq;
using System.Threading.Tasks;
using TamaNotch.Models;
using TamaNotch.Services.Bluetooth;
using TamaNotch.ViewModels;
using Xunit;

namespace TamaNotch.Tests;

public class BluetoothBatteryTests(Xunit.Abstractions.ITestOutputHelper output)
{
    private static BluetoothBatteryDevice Device(string address, int? percent, BluetoothDeviceKind kind = BluetoothDeviceKind.Mouse, string? name = null)
        => new(address, name ?? "Perangkat " + address, kind, percent);

    private static (MainViewModel Vm, ViewModelTestFactory.StubBluetoothBattery Battery, ViewModelTestFactory.MemorySettings Settings) Create()
    {
        var battery = new ViewModelTestFactory.StubBluetoothBattery();
        var settings = new ViewModelTestFactory.MemorySettings();
        settings.CurrentSettings.ReminderSoundEnabled = false;
        return (ViewModelTestFactory.CreateMain(settings, bluetoothBattery: battery), battery, settings);
    }

    [Theory]
    [InlineData("BluetoothLE#BluetoothLE00:11:22:33:44:55-aa:bb:cc:dd:ee:0f", "AABBCCDDEE0F")]
    [InlineData("Bluetooth#Bluetooth00:11:22:33:44:55-aa:bb:cc:dd:ee:0f", "AABBCCDDEE0F")]
    [InlineData("sesuatu yang lain", "")]
    public void Address_IsReadFromTheEndpointId(string id, string expected)
        => Assert.Equal(expected, BluetoothBatteryInfo.AddressFromEndpointId(id));

    [Theory]
    [InlineData(962, null, null, BluetoothDeviceKind.Mouse)]
    [InlineData(961, null, null, BluetoothDeviceKind.Keyboard)]
    [InlineData(964, null, null, BluetoothDeviceKind.Gamepad)]
    [InlineData(64, null, null, BluetoothDeviceKind.Phone)]
    [InlineData(null, 4, 1, BluetoothDeviceKind.Headset)]
    [InlineData(null, 4, 6, BluetoothDeviceKind.Headset)]
    [InlineData(null, 4, 5, BluetoothDeviceKind.Speaker)]
    [InlineData(null, 5, 0x10, BluetoothDeviceKind.Keyboard)]
    [InlineData(null, 5, 0x20, BluetoothDeviceKind.Mouse)]
    [InlineData(null, 5, 0x02, BluetoothDeviceKind.Gamepad)]
    [InlineData(null, 2, 3, BluetoothDeviceKind.Phone)]
    [InlineData(null, null, null, BluetoothDeviceKind.Other)]
    public void Kind_ComesFromAppearanceOrClassOfDevice(int? appearance, int? major, int? minor, BluetoothDeviceKind expected)
        => Assert.Equal(expected, BluetoothBatteryInfo.Classify(appearance, major, minor));

    [Fact]
    public void Merge_ReadsHandsFreeLevels_IgnoresDisconnectedDevices_AndJoinsDualModeDevices()
    {
        var merged = BluetoothBatteryInfo.Merge(
            new[]
            {
                Device("AAAAAAAAAAAA", null, BluetoothDeviceKind.Other, "Headset"),
                Device("AAAAAAAAAAAA", null, BluetoothDeviceKind.Headset, "Headset"),
                Device("BBBBBBBBBBBB", null, BluetoothDeviceKind.Keyboard, "Keyboard"),
                Device("CCCCCCCCCCCC", null, BluetoothDeviceKind.Mouse, "Mouse")
            },
            new[]
            {
                (@"BTHENUM\{0000111E-0000-1000-8000-00805F9B34FB}_VID&00010000\7&1&0&AAAAAAAAAAAA_C00000000", 60),
                (@"BTHLE\DEV_CCCCCCCCCCCC\7&2&0&CCCCCCCCCCCC", 45),
                (@"BTHLE\DEV_DDDDDDDDDDDD\7&3&0&DDDDDDDDDDDD", 5)
            });

        Assert.Equal(new[] { "Mouse", "Headset", "Keyboard" }, merged.Select(d => d.Name));
        Assert.Equal(new int?[] { 45, 60, null }, merged.Select(d => d.Percent));
        Assert.Equal(BluetoothDeviceKind.Headset, merged[1].Kind);
    }

    [Fact]
    public void LowBattery_AlertsOncePerDevice_AndRearmsAfterCharging()
    {
        var tracker = new LowBatteryTracker();
        Assert.Empty(tracker.Update(new[] { Device("A", 21), Device("B", null) }));
        Assert.Single(tracker.Update(new[] { Device("A", 20) }));
        Assert.Empty(tracker.Update(new[] { Device("A", 10) }));
        Assert.Empty(tracker.Update(Array.Empty<BluetoothBatteryDevice>()));
        Assert.Empty(tracker.Update(new[] { Device("A", 25) }));
        Assert.Empty(tracker.Update(new[] { Device("A", 18) }));
        Assert.Empty(tracker.Update(new[] { Device("A", 30) }));
        Assert.Single(tracker.Update(new[] { Device("A", 20) }));
    }

    [Fact]
    public void Pill_ShowsTheLowestDevice_OnlyWhileTheIslandIsOpen()
    {
        var (vm, battery, _) = Create();
        battery.Report(Device("A", 85, name: "Mouse"), Device("B", 60, BluetoothDeviceKind.Headset, "Headset"), Device("C", null, name: "Lama"));
        Assert.False(vm.ShowBluetoothBatteryPill);

        vm.OnMouseEnter();

        Assert.Equal(1, battery.Refreshes);
        Assert.True(vm.ShowBluetoothBatteryPill);
        Assert.Equal("60%", vm.BluetoothBatteryText);
        Assert.Equal("Headphones", vm.BluetoothBatteryIcon);
        Assert.Contains("Mouse: 85%", vm.BluetoothBatteryToolTip);
        Assert.Contains("Lama: tidak dilaporkan", vm.BluetoothBatteryToolTip);
        Assert.Equal(3, vm.BluetoothBatteryItems.Count);
    }

    [Fact]
    public void Pill_IsHidden_WhenNoDeviceReportsItsBattery()
    {
        var (vm, battery, _) = Create();
        vm.OnMouseEnter();
        battery.Report(Device("A", null));

        Assert.False(vm.ShowBluetoothBatteryPill);
        Assert.True(vm.HasBluetoothDevices);
    }

    [Fact]
    public void Setting_StartsAndStopsTheService_AndHidesEverything()
    {
        var (vm, battery, settings) = Create();
        vm.SyncBluetoothBatteryWithSettings();
        Assert.True(battery.IsRunning);
        vm.OnMouseEnter();
        battery.Report(Device("A", 85));

        settings.CurrentSettings.EnableBluetoothBattery = false;
        vm.SyncBluetoothBatteryWithSettings();

        Assert.False(battery.IsRunning);
        Assert.False(vm.ShowBluetoothBatteryPill);
        Assert.False(vm.HasBluetoothDevices);
    }

    [Fact]
    public void LowBattery_ShowsANotification_ThatCannotBeSnoozed()
    {
        var (vm, battery, _) = Create();
        battery.Report(Device("A", 15, name: "Mouse"));

        Assert.Equal(WellnessReminderKind.Battery, vm.ActiveWellnessNotification?.Kind);
        Assert.Contains("Mouse 15%", vm.ActiveWellnessNotification!.Message);
        Assert.False(vm.CanSnoozeWellness);

        vm.WellnessPrimaryActionCommand.Execute(null);
        Assert.Null(vm.ActiveWellnessNotification);
        battery.Report(Device("A", 14, name: "Mouse"));
        Assert.Null(vm.ActiveWellnessNotification);
    }

    [Fact]
    public void LowBattery_WaitsForAnActiveReminder()
    {
        var (vm, battery, _) = Create();
        vm.ShowWellnessNotification(new WellnessNotificationEvent { Kind = WellnessReminderKind.Drink, Title = "Minum" });
        battery.Report(Device("A", 15));
        Assert.Equal(WellnessReminderKind.Drink, vm.ActiveWellnessNotification?.Kind);

        vm.DismissWellnessNotificationCommand.Execute(null);

        Assert.Equal(WellnessReminderKind.Battery, vm.ActiveWellnessNotification?.Kind);
    }

    [Fact]
    public void LowBatteryAlert_CanBeTurnedOff()
    {
        var (vm, battery, settings) = Create();
        settings.CurrentSettings.BluetoothLowBatteryAlert = false;
        battery.Report(Device("A", 5));
        Assert.Null(vm.ActiveWellnessNotification);
    }

    [Fact]
    public async Task RealRead_DoesNotThrow_AndReturnsValidLevels()
    {
        var devices = await BluetoothBatteryService.ReadAsync();
        foreach (var d in devices) output.WriteLine($"{d.Name} | {d.Kind} | {d.Percent?.ToString() ?? "-"}");
        Assert.All(devices, d => Assert.True(d.Percent is null or (>= 0 and <= 100)));
    }
}
