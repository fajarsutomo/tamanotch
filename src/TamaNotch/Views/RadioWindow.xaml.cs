using System.Windows;
using System.Windows.Input;
using Point = System.Windows.Point;
using Size = System.Windows.Size;
using Vector = System.Windows.Vector;
using TamaNotch.Helpers;
using TamaNotch.Services.Settings;
using TamaNotch.ViewModels;

namespace TamaNotch.Views;

public partial class RadioWindow : Window
{
    private readonly MainViewModel _viewModel;
    private readonly ISettingsService _settingsService;
    private bool _isForceClose;

    public RadioWindow(MainViewModel viewModel, ISettingsService settingsService)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _settingsService = settingsService;
        DataContext = _viewModel;

        Loaded += RadioWindow_Loaded;
        LocationChanged += RadioWindow_LocationChanged;
        SizeChanged += RadioWindow_SizeChanged;

        _viewModel.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(MainViewModel.IsRadioWindowCompact))
            {
                Dispatcher.Invoke(() => UpdateCompactMode(_viewModel.IsRadioWindowCompact));
            }
        };
    }

    // Jangkar = posisi bilah mini. Mode penuh dibuka dari jangkar ke arah ruang kosong (WindowHelper.PlaceExpanded);
    // _expandShift = jangkar - posisi mode penuh, agar geseran mode penuh tidak tersimpan sebagai posisi mini.
    private const double MiniWidth = 360;
    private Point _anchor;
    private Size _miniSize = new(MiniWidth, 60);
    private Vector _expandShift;
    private bool _placing;

    private void RadioWindow_Loaded(object sender, RoutedEventArgs e)
    {
        WindowHelper.SetToolWindow(this);

        var s = _settingsService.CurrentSettings;
        if (s.RadioMiniLeft is double miniLeft && s.RadioMiniTop is double miniTop)
        {
            _anchor = new Point(miniLeft, miniTop);
        }
        else if (s.RadioWindowLeft > 0 && s.RadioWindowTop > 0)
        {
            _anchor = new Point(s.RadioWindowLeft, s.RadioWindowTop);   // posisi dari versi lama
        }
        else
        {
            var area = WindowHelper.GetWorkArea(this);
            _anchor = new Point(area.Left + (area.Width - MiniWidth) / 2.0, area.Top + 68);
        }

        UpdateCompactMode(_viewModel.IsRadioWindowCompact);
    }

    private void UpdateCompactMode(bool isCompact)
    {
        SizeToContent = SizeToContent.Height;
        if (isCompact)
        {
            MinWidth = 280;
            MinHeight = 0;
            Width = MiniWidth;
        }
        else
        {
            MinWidth = 340;
            MinHeight = 0;
            Width = 410;
        }

        // Ukuran baru (tinggi dari SizeToContent) baru pasti setelah layout; SizeChanged juga menata ulang bila ukurannya berubah.
        Dispatcher.InvokeAsync(ApplyPlacement, System.Windows.Threading.DispatcherPriority.Loaded);
    }

    /// <summary>Tata posisi dari jangkar: mode mini tepat di jangkar, mode penuh ke arah ruang kosong. Keduanya tetap di dalam layar.</summary>
    private void ApplyPlacement()
    {
        if (!IsLoaded || WindowState != WindowState.Normal || ActualWidth <= 0 || ActualHeight <= 0) return;

        var area = WindowHelper.GetWorkArea(this);
        Point target;
        if (_viewModel.IsRadioWindowCompact)
        {
            _miniSize = new Size(ActualWidth, ActualHeight);
            target = new Point(
                WindowHelper.ClampToArea(_anchor.X, ActualWidth, area.Left, area.Right),
                WindowHelper.ClampToArea(_anchor.Y, ActualHeight, area.Top, area.Bottom));
            _anchor = target;
            _expandShift = default;
        }
        else
        {
            target = WindowHelper.PlaceExpanded(area, _anchor, _miniSize, new Size(ActualWidth, ActualHeight));
            _expandShift = _anchor - target;
        }

        _placing = true;
        try
        {
            if (Left != target.X) Left = target.X;
            if (Top != target.Y) Top = target.Y;
        }
        finally
        {
            _placing = false;
        }

        SaveAnchor();
    }

    private void SaveAnchor()
    {
        var s = _settingsService.CurrentSettings;
        if (s.RadioMiniLeft == _anchor.X && s.RadioMiniTop == _anchor.Y) return;
        s.RadioMiniLeft = _anchor.X;
        s.RadioMiniTop = _anchor.Y;
        _settingsService.Save();
    }

    private void RadioWindow_LocationChanged(object? sender, EventArgs e)
    {
        // Hanya geseran oleh pengguna (DragMove) yang memindah jangkar; penataan oleh ApplyPlacement tidak.
        if (_placing || !IsLoaded || WindowState != WindowState.Normal) return;

        _anchor = new Point(Left, Top) + _expandShift;
        SaveAnchor();
    }

    private void RadioWindow_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        ApplyPlacement();

        if (!_viewModel.IsRadioWindowCompact && WindowState == WindowState.Normal && ActualWidth >= MinWidth)
        {
            _settingsService.CurrentSettings.RadioWindowWidth = ActualWidth;
            _settingsService.CurrentSettings.RadioWindowHeight = ActualHeight;
            _settingsService.Save();
        }
    }

    private void Border_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
        {
            try
            {
                DragMove();
            }
            catch { }
        }
    }

    private void Panel_CloseRequested(object? sender, EventArgs e)
    {
        _viewModel.IsRadioWindowOpen = false;
        this.HideToNotch();
    }

    public void ForceClose()
    {
        _isForceClose = true;
        Close();
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        if (!_isForceClose)
        {
            e.Cancel = true;
            _viewModel.IsRadioWindowOpen = false;
            this.HideToNotch();
            return;
        }

        base.OnClosing(e);
    }
}
