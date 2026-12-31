namespace TamaNotch.ViewModels;

public partial class SettingsViewModel
{
    public bool EnableBluetoothBattery
    {
        get => Settings.EnableBluetoothBattery;
        set => SetSetting(Settings.EnableBluetoothBattery, value, v => Settings.EnableBluetoothBattery = v, nameof(EnableBluetoothBattery));
    }

    public bool BluetoothLowBatteryAlert
    {
        get => Settings.BluetoothLowBatteryAlert;
        set => SetSetting(Settings.BluetoothLowBatteryAlert, value, v => Settings.BluetoothLowBatteryAlert = v, nameof(BluetoothLowBatteryAlert));
    }
}
