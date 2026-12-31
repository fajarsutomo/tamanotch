using System.Diagnostics;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;

namespace TamaNotch.Services.Bluetooth;

public interface IBluetoothBatteryService : IDisposable
{
    /// <summary>Dipicu setelah setiap pembacaan berhasil (bisa dari thread latar).</summary>
    event EventHandler? Updated;

    /// <summary>Perangkat yang terhubung pada pembacaan terakhir, baterai terendah lebih dulu.</summary>
    IReadOnlyList<BluetoothBatteryDevice> Devices { get; }

    void Start();
    void Stop();

    /// <summary>Baca ulang sekarang; diabaikan bila layanan berhenti, sedang membaca, atau baru saja membaca.</summary>
    Task RefreshAsync();
}

/// <summary>
/// Baterai perangkat Bluetooth dari properti yang sudah disimpan Windows (angka yang sama dengan Pengaturan Windows),
/// jadi perangkatnya sendiri tidak ditanyai. Level hanya diambil bila ada perangkat yang terhubung.
/// </summary>
public sealed class BluetoothBatteryService : IBluetoothBatteryService
{
    public static readonly TimeSpan PollInterval = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan MinRefreshGap = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan QueryTimeout = TimeSpan.FromSeconds(20);

    // DEVPKEY_Bluetooth_Battery
    private const string BatteryKey = "{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2";
    private const string BluetoothNodes = "System.Devices.DeviceInstanceId:~<\"BTH\"";
    private const string AppearanceKey = "System.Devices.Aep.Bluetooth.Le.Appearance";
    private const string CodMajorKey = "System.Devices.Aep.Bluetooth.Cod.Major";
    private const string CodMinorKey = "System.Devices.Aep.Bluetooth.Cod.Minor";

    private readonly object _gate = new();
    private System.Threading.Timer? _timer;
    private bool _reading;
    private DateTime _lastReadUtc = DateTime.MinValue;

    public event EventHandler? Updated;

    public IReadOnlyList<BluetoothBatteryDevice> Devices { get; private set; } = Array.Empty<BluetoothBatteryDevice>();

    public void Start()
    {
        lock (_gate)
        {
            _timer ??= new System.Threading.Timer(_ => _ = RefreshAsync(), null, TimeSpan.Zero, PollInterval);
        }
    }

    public void Stop()
    {
        lock (_gate)
        {
            _timer?.Dispose();
            _timer = null;
            _lastReadUtc = DateTime.MinValue;
            Devices = Array.Empty<BluetoothBatteryDevice>();
        }
    }

    public async Task RefreshAsync()
    {
        lock (_gate)
        {
            if (_timer == null || _reading || DateTime.UtcNow - _lastReadUtc < MinRefreshGap) return;
            _reading = true;
        }

        IReadOnlyList<BluetoothBatteryDevice>? devices = null;
        try
        {
            // Task.Run: jangan menahan thread UI yang memanggil saat island dibuka.
            devices = await Task.Run(ReadAsync).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            // Tanpa adapter Bluetooth atau layanan Windows sedang sibuk: pertahankan data lama, coba lagi nanti.
            Debug.WriteLine($"[BluetoothBattery] {ex.Message}");
        }

        lock (_gate)
        {
            _reading = false;
            _lastReadUtc = DateTime.UtcNow;
            if (devices == null || _timer == null) return;
            Devices = devices;
        }
        Updated?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Satu pembacaan langsung dari Windows.</summary>
    public static async Task<IReadOnlyList<BluetoothBatteryDevice>> ReadAsync()
    {
        var classic = FindConnectedAsync(BluetoothDevice.GetDeviceSelectorFromConnectionStatus(BluetoothConnectionStatus.Connected));
        var le = FindConnectedAsync(BluetoothLEDevice.GetDeviceSelectorFromConnectionStatus(BluetoothConnectionStatus.Connected));
        var connected = (await classic.ConfigureAwait(false)).Concat(await le.ConfigureAwait(false)).ToList();
        if (connected.Count == 0) return Array.Empty<BluetoothBatteryDevice>();

        var nodes = await DeviceInformation.FindAllAsync(BluetoothNodes, new[] { BatteryKey }, DeviceInformationKind.Device)
            .AsTask().WaitAsync(QueryTimeout).ConfigureAwait(false);
        var levels = nodes
            .Where(n => n.Properties.TryGetValue(BatteryKey, out var v) && v is byte)
            .Select(n => (n.Id, (int)(byte)n.Properties[BatteryKey]))
            .ToList();
        return BluetoothBatteryInfo.Merge(connected, levels);
    }

    private static async Task<IEnumerable<BluetoothBatteryDevice>> FindConnectedAsync(string selector)
    {
        var found = await DeviceInformation.FindAllAsync(selector, new[] { AppearanceKey, CodMajorKey, CodMinorKey }, DeviceInformationKind.AssociationEndpoint)
            .AsTask().WaitAsync(QueryTimeout).ConfigureAwait(false);
        return found.Select(d => new BluetoothBatteryDevice(
            BluetoothBatteryInfo.AddressFromEndpointId(d.Id),
            string.IsNullOrWhiteSpace(d.Name) ? "Perangkat Bluetooth" : d.Name.Trim(),
            BluetoothBatteryInfo.Classify(Number(d, AppearanceKey), Number(d, CodMajorKey), Number(d, CodMinorKey)),
            null));
    }

    private static int? Number(DeviceInformation device, string key)
        => device.Properties.TryGetValue(key, out var value) && value is IConvertible and not string
            ? Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture)
            : null;

    public void Dispose() => Stop();
}
