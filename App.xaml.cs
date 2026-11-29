using Microsoft.UI.Xaml;
using Microsoft.Win32;

namespace ClipDeck;

public partial class App : Application
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const int CmdOpen = 1, CmdClear = 2, CmdSettings = 3, CmdExit = 4;

    public static new App Current => (App)Application.Current;

    private Mutex? _mutex;
    private ClipStore? _store;
    private HostWindow? _host;
    private MainWindow? _window;
    private SettingsWindow? _settingsWindow;
    private bool _capturing, _pendingCapture;

    public string IconPath { get; } = Path.Combine(AppContext.BaseDirectory, "Assets", "ClipDeck.ico");
    public string HotkeyText => _host?.HotkeyText ?? "";

    public App()
    {
        InitializeComponent();
        UnhandledException += (_, e) =>
        {
            System.Diagnostics.Debug.WriteLine(e.Exception);
            e.Handled = true;
        };
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _mutex = new Mutex(true, Settings.Demo ? "ClipDeck.Demo.v1" : "ClipDeck.SingleInstance.v1", out bool isFirst);
        if (!isFirst) { Exit(); return; }

        // nếu đã bật khởi động cùng Windows, cập nhật đường dẫn theo bản đang chạy (vd. sau khi cài lại)
        if (IsStartupEnabled && !Settings.Demo) SetStartup(true);

        var settings = Settings.Current;
        _store = new ClipStore { MaxUnpinned = settings.MaxItems, RetentionDays = settings.RetentionDays };
        _store.Prune();
        settings.Changed += () =>
        {
            _store.MaxUnpinned = settings.MaxItems;
            _store.RetentionDays = settings.RetentionDays;
            _store.Prune();
        };

        _window = new MainWindow(_store, IconPath);
        _host = new HostWindow(IconPath);

        _host.ClipboardChanged += OnClipboardChanged;
        _host.HotkeyPressed += () => _window.Toggle();
        _host.TrayClicked += () => _window.ShowPopup();
        _host.BuildMenu += () => new List<(int, string, bool)>
        {
            (CmdOpen, $"Mở ClipDeck\t{_host.HotkeyText}", false),
            (CmdSettings, "Cài đặt…", false),
            (0, "", false),
            (CmdClear, "Xoá lịch sử (giữ mục đã ghim)", false),
            (0, "", false),
            (CmdExit, "Thoát", false),
        };
        _host.MenuCommand += OnMenu;

        _winV = new WinVOverride(_host, () => _window.Toggle());
        if (!Settings.Demo && settings.WinV != WinVMode.Off) _winV.Apply(settings.WinV);

        var cmdArgs = Environment.GetCommandLineArgs();
        if (cmdArgs.Contains("--settings")) OpenSettings();
        if (cmdArgs.Contains("--show")) _window.ShowPopup();
    }

    private WinVOverride? _winV;

    public WinVMode WinVMode => Settings.Demo ? Settings.Current.WinV : _winV?.Mode ?? WinVMode.Off;
    public bool WinVActive => Settings.Demo || (_winV?.IsActive ?? false);

    public void SetWinVMode(WinVMode mode)
    {
        if (_winV is null) return;
        _winV.Apply(mode);
        Settings.Current.WinV = mode;
        Settings.Current.Save();
    }

    private async void OnClipboardChanged()
    {
        if (ClipboardService.IsSuppressed || _store is null || _host is null) return;
        if (_capturing) { _pendingCapture = true; return; }
        _capturing = true;
        try
        {
            do
            {
                _pendingCapture = false;
                await Task.Delay(120); // gom các lần cập nhật dồn dập
                if (Native.ClipboardAsksToBeIgnored(_host.Handle)) continue;

                var settings = Settings.Current;
                var source = Native.ExeOfWindow(Native.GetClipboardOwner())
                             ?? Native.ExeOfWindow(Native.GetForegroundWindow());
                if (settings.IsExcluded(source)) continue;

                if (await ClipboardService.CaptureAsync(_store, settings)) _window?.Reload();
            } while (_pendingCapture);
        }
        finally { _capturing = false; }
    }

    private void OnMenu(int cmd)
    {
        switch (cmd)
        {
            case CmdOpen: _window?.ShowPopup(); break;
            case CmdSettings: OpenSettings(); break;
            case CmdClear: ClearHistory(); break;
            case CmdExit: Quit(); break;
        }
    }

    // ---------- API cho cửa sổ cài đặt ----------

    public void OpenSettings()
    {
        _window?.HidePopup();
        if (_settingsWindow is null)
        {
            _settingsWindow = new SettingsWindow();
            _settingsWindow.Closed += (_, _) => _settingsWindow = null;
        }
        _settingsWindow.ShowCentered();
    }

    public bool TrySetHotkey(uint mods, uint vk) => _host?.TrySetHotkey(mods, vk) ?? false;

    public void ClearHistory()
    {
        _store?.ClearUnpinned();
        _window?.Reload();
    }

    public (int total, int pinned) HistoryCount() =>
        _store is null ? (0, 0) : (_store.Count(), _store.Count(pinnedOnly: true));

    public static bool IsStartupEnabled =>
        Registry.CurrentUser.OpenSubKey(RunKey)?.GetValue("ClipDeck") is not null;

    public static void SetStartup(bool enable)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (enable) key.SetValue("ClipDeck", $"\"{Environment.ProcessPath}\"");
        else key.DeleteValue("ClipDeck", false);
    }

    private void Quit()
    {
        _settingsWindow?.Close();
        _winV?.Dispose(); // keyboard hook gỡ ngay; tuỳ chọn Registry giữ nguyên đến khi người dùng tắt
        _host?.Dispose();
        _window?.CloseForReal();
        _store?.Dispose();
        _mutex?.ReleaseMutex();
        Exit();
    }
}
