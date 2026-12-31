namespace TamaNotch.Services.Bluetooth;

public enum BluetoothDeviceKind
{
    Other,
    Mouse,
    Keyboard,
    Headset,
    Speaker,
    Phone,
    Gamepad
}

/// <summary>Perangkat Bluetooth yang sedang terhubung. Percent null = perangkat tidak melaporkan baterainya.</summary>
public sealed record BluetoothBatteryDevice(string Address, string Name, BluetoothDeviceKind Kind, int? Percent);

/// <summary>Logika murni (mudah diuji) di balik pembacaan baterai Bluetooth.</summary>
public static class BluetoothBatteryInfo
{
    /// <summary>Alamat dari id AEP, mis. "BluetoothLE#BluetoothLE00:11:..-aa:bb:cc:dd:ee:ff" menjadi "AABBCCDDEEFF"; kosong bila tidak dikenali.</summary>
    public static string AddressFromEndpointId(string id)
    {
        var address = id[(id.LastIndexOf('-') + 1)..].Replace(":", string.Empty).ToUpperInvariant();
        return address.Length == 12 && address.All(Uri.IsHexDigit) ? address : string.Empty;
    }

    /// <summary>
    /// Jenis perangkat: Appearance (Bluetooth LE) atau Class of Device (Bluetooth klasik).
    /// </summary>
    public static BluetoothDeviceKind Classify(int? appearance, int? codMajor, int? codMinor)
    {
        if (appearance is { } a and > 0)
        {
            switch (a)
            {
                case 961: return BluetoothDeviceKind.Keyboard;
                case 962: return BluetoothDeviceKind.Mouse;
                case 963 or 964: return BluetoothDeviceKind.Gamepad;
            }

            // 10 bit atas = kategori, 6 bit bawah = subkategori.
            switch (a >> 6)
            {
                case 1: return BluetoothDeviceKind.Phone;
                case 33: return BluetoothDeviceKind.Speaker;
                case 37: return BluetoothDeviceKind.Headset;
            }
        }

        var minor = codMinor ?? 0;
        return codMajor switch
        {
            2 => BluetoothDeviceKind.Phone,
            4 => minor is 5 or 7 or 10 ? BluetoothDeviceKind.Speaker : BluetoothDeviceKind.Headset,
            // Perangkat input: 2 bit atas minor = keyboard/pointer, 4 bit bawah = joystick/gamepad.
            5 when (minor & 0x10) != 0 => BluetoothDeviceKind.Keyboard,
            5 when (minor & 0x20) != 0 => BluetoothDeviceKind.Mouse,
            5 when (minor & 0x0F) is 1 or 2 => BluetoothDeviceKind.Gamepad,
            _ => BluetoothDeviceKind.Other
        };
    }

    /// <summary>
    /// Gabungkan perangkat terhubung dengan level baterai per node PnP. Id node memuat alamat perangkat, jadi level
    /// milik profil Hands-Free headset pun ikut terbaca. Perangkat dual-mode (klasik dan LE) dijadikan satu.
    /// </summary>
    public static IReadOnlyList<BluetoothBatteryDevice> Merge(
        IEnumerable<BluetoothBatteryDevice> connected, IReadOnlyCollection<(string NodeId, int Percent)> levels)
        => connected
            .Where(d => d.Address.Length > 0)
            .GroupBy(d => d.Address)
            .Select(g =>
            {
                var device = g.FirstOrDefault(d => d.Kind != BluetoothDeviceKind.Other) ?? g.First();
                var found = levels
                    .Where(l => l.Percent is >= 0 and <= 100 && l.NodeId.Contains(device.Address, StringComparison.OrdinalIgnoreCase))
                    .Select(l => (int?)l.Percent)
                    .Min();
                return device with { Percent = found };
            })
            .OrderBy(d => d.Percent ?? int.MaxValue)
            .ThenBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
}

/// <summary>
/// Penanda baterai lemah: satu peringatan per perangkat, aktif lagi setelah baterainya terisi. Status diingat saat
/// perangkat terputus agar sambungan yang putus-nyambung tidak mengulang peringatan.
/// </summary>
public sealed class LowBatteryTracker
{
    public const int LowPercent = 20;
    public const int RearmPercent = 30;

    private readonly HashSet<string> _alerted = new();

    /// <summary>Perangkat yang baru saja menjadi lemah pada pembacaan ini.</summary>
    public IReadOnlyList<BluetoothBatteryDevice> Update(IEnumerable<BluetoothBatteryDevice> devices)
    {
        var low = new List<BluetoothBatteryDevice>();
        foreach (var device in devices)
        {
            if (device.Percent is not { } percent) continue;
            if (percent >= RearmPercent) _alerted.Remove(device.Address);
            else if (percent <= LowPercent && _alerted.Add(device.Address)) low.Add(device);
        }
        return low;
    }
}
