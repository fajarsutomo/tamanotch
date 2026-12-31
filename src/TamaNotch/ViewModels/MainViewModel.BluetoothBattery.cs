using System.Windows.Threading;
using TamaNotch.Models;
using TamaNotch.Services.Bluetooth;

namespace TamaNotch.ViewModels;

/// <summary>Satu perangkat di daftar baterai Bluetooth (panel Monitor).</summary>
public sealed record BluetoothBatteryItem(string Name, string Icon, string PercentText, System.Windows.Media.Brush? Brush)
{
    /// <summary>Tanpa warna khusus teks mengikuti tema.</summary>
    public bool HasLevel => Brush != null;
}

/// <summary>Baterai perangkat Bluetooth: pil di baris info island, daftar di panel Monitor, dan peringatan baterai lemah.</summary>
public partial class MainViewModel
{
    private IBluetoothBatteryService _bluetoothBattery = null!;
    private Dispatcher _bluetoothDispatcher = null!;
    private readonly LowBatteryTracker _lowBatteryTracker = new();
    private WellnessNotificationEvent? _pendingBatteryNotification;

    public IBluetoothBatteryService BluetoothBatteryService => _bluetoothBattery;

    private void InitializeBluetoothBattery(IBluetoothBatteryService? service)
    {
        _bluetoothBattery = service ?? new BluetoothBatteryService();
        _bluetoothDispatcher = Dispatcher.CurrentDispatcher;
        _bluetoothBattery.Updated += (s, e) =>
        {
            if (_bluetoothDispatcher.CheckAccess()) ApplyBluetoothBattery();
            else _bluetoothDispatcher.BeginInvoke(ApplyBluetoothBattery);
        };
    }

    /// <summary>Dipanggil saat start dan setelah Pengaturan ditutup.</summary>
    public void SyncBluetoothBatteryWithSettings()
    {
        if (Settings.EnableBluetoothBattery)
        {
            _bluetoothBattery.Start();
        }
        else
        {
            _bluetoothBattery.Stop();
            _pendingBatteryNotification = null;
        }
        RaiseBluetoothBatteryChanged();
    }

    private IReadOnlyList<BluetoothBatteryDevice> BluetoothDevices
        => Settings.EnableBluetoothBattery ? _bluetoothBattery.Devices : Array.Empty<BluetoothBatteryDevice>();

    /// <summary>Perangkat dengan baterai terendah; null bila tidak ada yang melaporkan baterainya.</summary>
    private BluetoothBatteryDevice? LowestBluetoothDevice
        => BluetoothDevices.Where(d => d.Percent.HasValue).MinBy(d => d.Percent);

    public bool ShowBluetoothBatteryPill => ShowComponentIcons && LowestBluetoothDevice != null;

    public string BluetoothBatteryText => LowestBluetoothDevice is { } d ? $"{d.Percent}%" : string.Empty;

    public string BluetoothBatteryIcon => BluetoothIcon(LowestBluetoothDevice?.Kind ?? BluetoothDeviceKind.Other);

    public System.Windows.Media.Brush? BluetoothBatteryBrush => BluetoothBrush(LowestBluetoothDevice?.Percent);

    public string BluetoothBatteryToolTip => "Baterai perangkat Bluetooth\n"
        + string.Join("\n", BluetoothDevices.Select(d => $"{d.Name}: {BluetoothPercentText(d.Percent)}"));

    public bool HasBluetoothDevices => BluetoothDevices.Count > 0;

    public IReadOnlyList<BluetoothBatteryItem> BluetoothBatteryItems => BluetoothDevices
        .Select(d => new BluetoothBatteryItem(d.Name, BluetoothIcon(d.Kind), BluetoothPercentText(d.Percent), BluetoothBrush(d.Percent)))
        .ToList();

    private static string BluetoothPercentText(int? percent) => percent is { } p ? $"{p}%" : "tidak dilaporkan";

    public static string BluetoothIcon(BluetoothDeviceKind kind) => kind switch
    {
        BluetoothDeviceKind.Mouse => "Mouse",
        BluetoothDeviceKind.Keyboard => "Keyboard",
        BluetoothDeviceKind.Headset => "Headphones",
        BluetoothDeviceKind.Speaker => "Speaker",
        BluetoothDeviceKind.Phone => "PhoneAndroid",
        BluetoothDeviceKind.Gamepad => "SportsEsports",
        _ => "Bluetooth"
    };

    /// <summary>Hijau, oranye (40% ke bawah), merah (20% ke bawah); warnanya sama dengan pil uptime.</summary>
    private static System.Windows.Media.Brush? BluetoothBrush(int? percent)
    {
        if (percent is not { } p) return null;
        var brushes = Services.Theme.ThemeService.Current == Services.Theme.ThemeService.Light ? UptimeBrushesLight : UptimeBrushes;
        return brushes[p <= LowBatteryTracker.LowPercent ? 3 : p <= 40 ? 2 : 0];
    }

    private void RaiseBluetoothBatteryChanged()
    {
        OnPropertyChanged(nameof(ShowBluetoothBatteryPill));
        OnPropertyChanged(nameof(BluetoothBatteryText));
        OnPropertyChanged(nameof(BluetoothBatteryIcon));
        OnPropertyChanged(nameof(BluetoothBatteryBrush));
        OnPropertyChanged(nameof(BluetoothBatteryToolTip));
        OnPropertyChanged(nameof(HasBluetoothDevices));
        OnPropertyChanged(nameof(BluetoothBatteryItems));
    }

    private void ApplyBluetoothBattery()
    {
        RaiseBluetoothBatteryChanged();
        if (!Settings.EnableBluetoothBattery || !Settings.BluetoothLowBatteryAlert) return;

        var low = _lowBatteryTracker.Update(BluetoothDevices);
        if (low.Count == 0) return;

        var evt = new WellnessNotificationEvent
        {
            Kind = WellnessReminderKind.Battery,
            Title = "Baterai lemah",
            Message = string.Join(", ", low.Select(d => $"{d.Name} {d.Percent}%")),
            PrimaryActionText = "Mengerti"
        };

        // Jangan menimpa pengingat minum/gerak yang masih tampil; tunggu sampai ditutup.
        if (HasActiveWellnessNotification) _pendingBatteryNotification = evt;
        else OnWellnessReminder(evt);
    }

    private void ShowPendingBatteryNotification()
    {
        if (_pendingBatteryNotification is not { } evt) return;
        _pendingBatteryNotification = null;
        OnWellnessReminder(evt);
    }
}
