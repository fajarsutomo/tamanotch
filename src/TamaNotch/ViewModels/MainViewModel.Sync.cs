using System.Diagnostics;
using System.Windows.Input;
using System.Windows.Threading;
using TamaNotch.Helpers;
using TamaNotch.Models;
using TamaNotch.Services.Sync;
using TamaNotch.Services.Update;

namespace TamaNotch.ViewModels;

public partial class MainViewModel
{
    private readonly IGoogleDriveSyncService _googleDriveSyncService;

    private readonly IUpdateService _updateService;

    // Google Drive Sync Properties
    public IGoogleDriveSyncService GoogleDriveSyncService => _googleDriveSyncService;

    public IUpdateService UpdateService => _updateService;

    private bool _isCheckingOrInstallingUpdate;

    private string _updateActionStatusText = string.Empty;

    public string UpdateActionStatusText
    {
        get => _updateActionStatusText;
        private set
        {
            if (SetProperty(ref _updateActionStatusText, value))
            {
                OnPropertyChanged(nameof(VersionButtonText));
                OnPropertyChanged(nameof(VersionButtonTooltip));
            }
        }
    }

    public string CurrentVersionText => $"v{_updateService.CurrentVersion}";

    public string VersionButtonText => !string.IsNullOrWhiteSpace(_updateActionStatusText)
        ? _updateActionStatusText
        : (HasAvailableUpdate && !string.IsNullOrWhiteSpace(AvailableUpdateVersion)
            ? $"Click to Update {(AvailableUpdateVersion.StartsWith("v", StringComparison.OrdinalIgnoreCase) ? AvailableUpdateVersion : "v" + AvailableUpdateVersion)}"
            : CurrentVersionText);

    public string VersionButtonTooltip => HasAvailableUpdate && !string.IsNullOrWhiteSpace(AvailableUpdateVersion)
        ? $"Pembaruan v{AvailableUpdateVersion} tersedia! (Saat ini: {CurrentVersionText}) — Klik untuk langsung download & install"
        : $"Versi Aplikasi TAMANOTCH {CurrentVersionText} — Klik untuk langsung cek, download, dan install pembaruan";

    private bool _hasAvailableUpdate;

    public bool HasAvailableUpdate
    {
        get => _hasAvailableUpdate;
        set
        {
            if (SetProperty(ref _hasAvailableUpdate, value))
            {
                OnPropertyChanged(nameof(VersionButtonText));
                OnPropertyChanged(nameof(VersionButtonTooltip));
            }
        }
    }

    private string _availableUpdateVersion = string.Empty;

    public string AvailableUpdateVersion
    {
        get => _availableUpdateVersion;
        set
        {
            if (SetProperty(ref _availableUpdateVersion, value))
            {
                OnPropertyChanged(nameof(VersionButtonText));
                OnPropertyChanged(nameof(VersionButtonTooltip));
            }
        }
    }

    private UpdateInfo? _availableUpdateInfo;

    public UpdateInfo? AvailableUpdateInfo
    {
        get => _availableUpdateInfo;
        set => SetProperty(ref _availableUpdateInfo, value);
    }

    public ICommand OpenUpdateCommand { get; }

    public bool IsGoogleDriveConnected => _googleDriveSyncService.IsConnected;

    public bool IsGoogleDriveSyncing => _googleDriveSyncService.IsSyncing;

    public string GoogleDriveUserEmail => _googleDriveSyncService.UserEmail;

    public string GoogleDriveSyncStatus => _googleDriveSyncService.SyncStatus;

    public string GoogleDriveStatusButtonText
    {
        get
        {
            if (IsGoogleDriveSyncing) return "Menyinkronkan...";
            if (IsGoogleDriveConnected) return "Drive";
            return "Drive: Belum Konek";
        }
    }

    public string GoogleDriveSyncTooltip => _googleDriveSyncService.IsConnected
        ? $"Google Drive ({_googleDriveSyncService.UserEmail}): {_googleDriveSyncService.SyncStatus}\nKlik untuk sinkronkan sekarang"
        : "Google Drive belum terhubung.\nKlik untuk menghubungkan dan login akun Google";

    public ICommand SyncGoogleDriveCommand { get; }

    private DispatcherTimer? _cloudSyncPollingTimer;

    private void StartCloudSyncPollingTimer()
    {
        if (System.Windows.Application.Current?.Dispatcher == null) return;

        _cloudSyncPollingTimer?.Stop();
        _cloudSyncPollingTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(10) };
        _cloudSyncPollingTimer.Tick += async (s, e) =>
        {
            try
            {
                if (_googleDriveSyncService.IsConnected && Settings.GoogleDriveAutoSync && !_googleDriveSyncService.IsSyncing)
                {
                    await _googleDriveSyncService.CheckForRemoteChangesAsync();
                }
            }
            catch { }
        };
        _cloudSyncPollingTimer.Start();
    }

    // --- Pembaruan otomatis di latar belakang ---

    private static readonly TimeSpan UpdateCheckInterval = TimeSpan.FromHours(6);

    private static readonly TimeSpan AutoInstallPollInterval = TimeSpan.FromMinutes(1);

    private DispatcherTimer? _updateCheckTimer;

    private DispatcherTimer? _autoInstallTimer;

    private string? _pendingInstallerPath;

    /// <summary>Cek pertama 3 detik setelah start, lalu tiap 6 jam (aplikasi bisa berjalan berhari-hari).</summary>
    private void StartAutoUpdateChecks()
    {
        if (System.Windows.Application.Current?.Dispatcher == null) return;

        _updateCheckTimer?.Stop();
        _updateCheckTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        _updateCheckTimer.Tick += async (s, e) =>
        {
            _updateCheckTimer.Interval = UpdateCheckInterval;
            await CheckForUpdatesInBackgroundAsync();
        };
        _updateCheckTimer.Start();
    }

    private async Task CheckForUpdatesInBackgroundAsync()
    {
        if (!Settings.AutoCheckUpdates || _isCheckingOrInstallingUpdate || _pendingInstallerPath != null) return;

        try
        {
            var update = await _updateService.CheckForUpdatesAsync();
            if (update == null || !update.IsNewerVersion) return;

            AvailableUpdateInfo = update;
            AvailableUpdateVersion = $"v{update.Version.TrimStart('v', 'V')}";
            HasAvailableUpdate = true;

            if (!Settings.AutoInstallUpdates || string.IsNullOrWhiteSpace(update.DownloadUrl)) return;

            _isCheckingOrInstallingUpdate = true;
            try
            {
                _pendingInstallerPath = await _updateService.DownloadUpdateAsync(update.DownloadUrl);
            }
            finally
            {
                _isCheckingOrInstallingUpdate = false;
            }

            _autoInstallTimer?.Stop();
            _autoInstallTimer = new DispatcherTimer { Interval = AutoInstallPollInterval };
            _autoInstallTimer.Tick += (s, e) => TryAutoInstallPendingUpdate();
            _autoInstallTimer.Start();
        }
        catch
        {
            // Jaringan/unduhan gagal: dicoba lagi pada cek berikutnya.
            _pendingInstallerPath = null;
        }
    }

    private void TryAutoInstallPendingUpdate()
    {
        var installerPath = _pendingInstallerPath;
        if (installerPath == null || !Settings.AutoInstallUpdates || _isCheckingOrInstallingUpdate)
        {
            if (!Settings.AutoInstallUpdates) _autoInstallTimer?.Stop();
            return;
        }

        bool playbackActive = IsAudioActive || IsRadioBuffering || IsLiveTvBuffering || IsQuranLoading;
        bool adhanActive = PrayerAudioHelper.IsPlaying || _adhanInterruption != null;
        if (!UpdateInstallPolicy.IsGoodMomentToInstall(playbackActive, adhanActive, !IsCompactMode, UserIdleHelper.GetIdleTime()))
            return;

        _autoInstallTimer?.Stop();
        _isCheckingOrInstallingUpdate = true;
        try
        {
            _updateService.LaunchInstallerAndExit(installerPath);
        }
        catch
        {
            // File installer hilang (mis. folder Temp dibersihkan): unduh ulang pada cek berikutnya.
            _pendingInstallerPath = null;
            _isCheckingOrInstallingUpdate = false;
        }
    }

    public async Task CheckAndInstallUpdateAsync()
    {
        if (_isCheckingOrInstallingUpdate) return;
        _isCheckingOrInstallingUpdate = true;

        try
        {
            if (!HasAvailableUpdate || AvailableUpdateInfo == null)
            {
                UpdateActionStatusText = "Mengecek...";
                var update = await _updateService.CheckForUpdatesAsync();
                if (update != null && update.IsNewerVersion)
                {
                    AvailableUpdateInfo = update;
                    AvailableUpdateVersion = $"v{update.Version.TrimStart('v', 'V')}";
                    HasAvailableUpdate = true;
                }
                else if (update != null)
                {
                    UpdateActionStatusText = "Sudah terbaru ✓";
                    RequestShowTrayNotification?.Invoke("Pembaruan TAMANOTCH", $"Aplikasi sudah menggunakan versi terbaru ({CurrentVersionText}).");
                    await Task.Delay(2200);
                    UpdateActionStatusText = string.Empty;
                    return;
                }
                else
                {
                    UpdateActionStatusText = "Gagal cek";
                    await Task.Delay(2200);
                    UpdateActionStatusText = string.Empty;
                    return;
                }
            }

            if (AvailableUpdateInfo != null)
            {
                if (!string.IsNullOrWhiteSpace(AvailableUpdateInfo.DownloadUrl))
                {
                    UpdateActionStatusText = "Unduh 0%";
                    var progress = new Progress<double>(pct =>
                    {
                        UpdateActionStatusText = $"Unduh {pct:0}%";
                    });
                    var installerPath = await _updateService.DownloadUpdateAsync(AvailableUpdateInfo.DownloadUrl, progress);
                    UpdateActionStatusText = "Menginstal...";
                    await Task.Delay(400);
                    _updateService.LaunchInstallerAndExit(installerPath);
                }
                else if (!string.IsNullOrWhiteSpace(AvailableUpdateInfo.ReleasePageUrl))
                {
                    UpdateActionStatusText = string.Empty;
                    try
                    {
                        Process.Start(new ProcessStartInfo(AvailableUpdateInfo.ReleasePageUrl) { UseShellExecute = true });
                    }
                    catch { }
                }
            }
        }
        catch (Exception ex)
        {
            UpdateActionStatusText = "Gagal update";
            RequestShowTrayNotification?.Invoke("Pembaruan TAMANOTCH", $"Gagal mengunduh pembaruan: {ex.Message}");
            await Task.Delay(2200);
            UpdateActionStatusText = string.Empty;
        }
        finally
        {
            _isCheckingOrInstallingUpdate = false;
        }
    }

    private void OnTimelineUpdated(object? sender, TimeSpan position)
    {
        App.Current?.Dispatcher.Invoke(() =>
        {
            _baseTrackPosition = position;
            _playbackStopwatch.Restart();
            UpdateTimelineAndLyrics();
        });
    }

    private void UpdateTimelineAndLyrics()
    {
        if (CurrentTrack == null) return;

        TimeSpan currentPos;
        if (CurrentTrack.IsPlaying)
        {
            var elapsed = _playbackStopwatch.Elapsed * CurrentTrack.PlaybackRate;
            currentPos = _baseTrackPosition + elapsed;
            if (CurrentTrack.Duration > TimeSpan.Zero && currentPos > CurrentTrack.Duration)
            {
                currentPos = CurrentTrack.Duration;
            }
        }
        else
        {
            currentPos = _baseTrackPosition;
        }

        CurrentPositionSeconds = currentPos.TotalSeconds;
        DurationSeconds = CurrentTrack.Duration.TotalSeconds;

        var posStr = FormatTimeSpan(currentPos);
        var durStr = FormatTimeSpan(CurrentTrack.Duration);
        FormattedTime = $"{posStr} / {durStr}";

        // Update Lyrics
        if (CurrentLyrics == null)
        {
            ActiveLyric = "Memuat lirik...";
            PreviousLyric = string.Empty;
            NextLyric = string.Empty;
            return;
        }

        if (!CurrentLyrics.IsSynced || CurrentTrack.IsPositionUnknown)
        {
            ActiveLyric = PlainTextOf(CurrentLyrics);
            PreviousLyric = string.Empty;
            NextLyric = string.Empty;
            return;
        }

        var effectivePos = currentPos + TimeSpan.FromSeconds(ManualOffsetSeconds);
        var idx = LrcParser.GetActiveLineIndex(CurrentLyrics.Lines, effectivePos);

        if (idx != _activeLyricIndex)
        {
            _activeLyricIndex = idx;
            if (idx >= 0 && idx < CurrentLyrics.Lines.Count)
            {
                ActiveLyric = CurrentLyrics.Lines[idx].Text;
                PreviousLyric = idx > 0 ? CurrentLyrics.Lines[idx - 1].Text : string.Empty;
                NextLyric = idx < CurrentLyrics.Lines.Count - 1 ? CurrentLyrics.Lines[idx + 1].Text : string.Empty;
            }
            else
            {
                ActiveLyric = "♪ ♪ ♪";
                PreviousLyric = string.Empty;
                NextLyric = CurrentLyrics.Lines.Count > 0 ? CurrentLyrics.Lines[0].Text : string.Empty;
            }
        }
    }

    /// <summary>Teks lirik tanpa sinkron; lirik bersinkron tanpa teks polos disusun dari barisnya.</summary>
    public static string PlainTextOf(SongLyrics lyrics)
        => !string.IsNullOrWhiteSpace(lyrics.PlainLyrics) || !lyrics.IsSynced
            ? lyrics.PlainLyrics
            : string.Join("\n", lyrics.Lines.Select(l => l.Text).Where(t => !string.IsNullOrWhiteSpace(t)));

    private readonly object _autoSyncLock = new();

    private bool _isAutoSyncRunning = false;

    /// <summary>Snapshot terbaru yang menunggu diunggah; null bila tidak ada.</summary>
    private List<TodoItem>? _pendingAutoSyncSnapshot;

    /// <summary>
    /// Unggah daftar Todo ke Google Drive di latar. Snapshot diambil di thread pemanggil (thread yang mengubah Todos),
    /// bukan di thread latar: membaca koleksi yang sedang diubah bisa melempar exception, dan dulu exception itu
    /// membuat penanda "sedang berjalan" tidak pernah direset sehingga semua auto-sync berikutnya diam-diam terlewat.
    /// Perubahan yang datang selama unggahan berjalan digabung; hanya snapshot terbaru yang diunggah berikutnya.
    /// </summary>
    private void ScheduleAutoSync()
    {
        if (!_googleDriveSyncService.IsConnected || !Settings.GoogleDriveAutoSync) return;

        var snapshot = Todos.Select(t => t.ToModel()).ToList();
        lock (_autoSyncLock)
        {
            _pendingAutoSyncSnapshot = snapshot;
            if (_isAutoSyncRunning) return;
            _isAutoSyncRunning = true;
        }

        _ = Task.Run(async () =>
        {
            while (true)
            {
                List<TodoItem>? next;
                lock (_autoSyncLock)
                {
                    next = _pendingAutoSyncSnapshot;
                    _pendingAutoSyncSnapshot = null;
                    if (next == null)
                    {
                        _isAutoSyncRunning = false;
                        break;
                    }
                }

                try
                {
                    if (_googleDriveSyncService.IsConnected && Settings.GoogleDriveAutoSync)
                    {
                        await _googleDriveSyncService.UploadTodosAsync(next);
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"AutoSync error: {ex.Message}");
                }
            }
        });
    }

    public async Task HandleGoogleDriveClickAsync()
    {
        if (!_googleDriveSyncService.IsConnected)
        {
            try
            {
                RequestShowTrayNotification?.Invoke("Google Drive", "Membuka browser untuk login akun Google...");
                var success = await _googleDriveSyncService.AuthenticateAsync();
                if (success)
                {
                    RequestShowTrayNotification?.Invoke("Google Drive", $"Berhasil terhubung sebagai {_googleDriveSyncService.UserEmail}!");
                    await SyncWithGoogleDriveAsync();
                }
                else
                {
                    System.Windows.MessageBox.Show(
                        $"Tidak dapat login ke Google Drive:\n{_googleDriveSyncService.SyncStatus}",
                        "TAMANOTCH - Google Drive",
                        System.Windows.MessageBoxButton.OK,
                        System.Windows.MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show(
                    $"Gagal otentikasi Google Drive:\n{ex.Message}",
                    "TAMANOTCH - Google Drive Error",
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Error);
            }
        }
        else
        {
            await SyncWithGoogleDriveAsync();
        }
    }

    public async Task SyncWithGoogleDriveAsync()
    {
        if (!_googleDriveSyncService.IsConnected) return;

        var deletedIds = _todoService.GetDeletedIds();
        var merged = await _googleDriveSyncService.SyncAsync(Todos.Select(t => t.ToModel()), deletedIds);
        if (merged != null)
        {
            OnTodosSyncedFromCloud(merged);
        }
    }
}
