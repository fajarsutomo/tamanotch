using System.Windows;
using System.Windows.Input;
using TamaNotch.Helpers;
using TamaNotch.Services.Settings;
using TamaNotch.ViewModels;

namespace TamaNotch.Views;

/// <summary>Sticky note yang dilepas dari island: jendela melayang sendiri dengan daftar akun/catatan vertikal.</summary>
public partial class NotesWindow : Window
{
    private readonly MainViewModel _viewModel;
    private readonly ISettingsService _settingsService;
    private bool _isForceClose;
    private bool _isLoaded;

    public NotesWindow(MainViewModel viewModel, ISettingsService settingsService)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _settingsService = settingsService;
        DataContext = _viewModel;

        var s = _settingsService.CurrentSettings;
        if (s.NotesWindowWidth >= MinWidth) Width = s.NotesWindowWidth;

        Loaded += NotesWindow_Loaded;
        LocationChanged += (_, _) => SaveBounds();
        SizeChanged += (_, _) => SaveBounds();

        _viewModel.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(MainViewModel.IsNotesWindowCompact))
                Dispatcher.Invoke(() => UpdateCompactMode(_viewModel.IsNotesWindowCompact));
        };
        UpdateCompactMode(_viewModel.IsNotesWindowCompact);
    }

    private const double ExpandedMinHeight = 260;

    private bool _isSwitchingMode;

    /// <summary>
    /// Diperkecil: tinggi mengikuti isi satu baris (SizeToContent, seperti mini player Radio; tema Glass membuang margin
    /// bayangan sehingga tinggi tetap tidak bisa dipakai) dan ukuran dikunci. Diperluas: ukuran terakhir yang disimpan dan
    /// bisa diubah lewat grip. Posisi atas dikembalikan setelah layout karena pergantian ukuran sempat menggeser jendela
    /// ke tepi atas layar. Ukuran hanya disimpan dalam mode penuh, dan tidak selama peralihan (mengubah MinHeight langsung
    /// memicu SizeChanged dengan tinggi sementara).
    /// </summary>
    private void UpdateCompactMode(bool isCompact)
    {
        var savedHeight = _settingsService.CurrentSettings.NotesWindowHeight;
        var top = Top;
        _isSwitchingMode = true;
        try
        {
            if (isCompact)
            {
                ResizeMode = ResizeMode.NoResize;
                MinHeight = 0;
                SizeToContent = SizeToContent.Height;
            }
            else
            {
                SizeToContent = SizeToContent.Manual;
                MinHeight = ExpandedMinHeight;
                Height = savedHeight >= ExpandedMinHeight ? savedHeight : 560;
                ResizeMode = ResizeMode.CanResizeWithGrip;
            }
        }
        finally
        {
            _isSwitchingMode = false;
        }

        if (_isLoaded && !double.IsNaN(top))
        {
            Dispatcher.InvokeAsync(() => { if (Top != top) Top = top; }, System.Windows.Threading.DispatcherPriority.Loaded);
        }
    }

    private void NotesWindow_Loaded(object sender, RoutedEventArgs e)
    {
        WindowHelper.SetToolWindow(this);

        var s = _settingsService.CurrentSettings;
        if (s.NotesWindowLeft > 0 && s.NotesWindowTop > 0)
        {
            Left = s.NotesWindowLeft;
            Top = s.NotesWindowTop;
        }
        else
        {
            var primary = System.Windows.Forms.Screen.PrimaryScreen;
            if (primary != null)
            {
                var workArea = primary.WorkingArea;
                var source = PresentationSource.FromVisual(this);
                double dpiX = source?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;
                double dpiY = source?.CompositionTarget?.TransformToDevice.M22 ?? 1.0;

                // Bawaan: menempel di sisi kanan layar, di bawah island.
                Left = workArea.Right / dpiX - Width - 24;
                Top = workArea.Top / dpiY + 68;
            }
        }

        WindowHelper.EnsureInVisibleScreen(this);
        _isLoaded = true;
    }

    private void SaveBounds()
    {
        if (!_isLoaded || WindowState != WindowState.Normal || Left <= 0 || Top <= 0) return;
        var s = _settingsService.CurrentSettings;
        s.NotesWindowLeft = Left;
        s.NotesWindowTop = Top;
        if (!_viewModel.IsNotesWindowCompact && !_isSwitchingMode && ActualHeight >= ExpandedMinHeight)
        {
            s.NotesWindowWidth = ActualWidth;
            s.NotesWindowHeight = ActualHeight;
        }
        _settingsService.Save();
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

    private void Panel_CloseRequested(object? sender, EventArgs e) => _viewModel.IsNotesWindowOpen = false;

    private void CompactClose_Click(object sender, RoutedEventArgs e) => _viewModel.IsNotesWindowOpen = false;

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
            _viewModel.IsNotesWindowOpen = false;
            return;
        }

        _viewModel.SaveNotes();
        base.OnClosing(e);
    }
}
