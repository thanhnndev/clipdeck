using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.UI.Dispatching;
using Microsoft.Win32;
using static ClipDeck.Native;

namespace ClipDeck;

public enum WinVMode
{
    /// <summary>Không đụng tới Win+V của Windows.</summary>
    Off = 0,
    /// <summary>Chặn Win+V bằng low-level keyboard hook. Không sửa hệ thống.</summary>
    Hook = 1,
    /// <summary>Tắt Win+V của Explorer qua Registry (DisabledHotkeys) rồi tự đăng ký Win+V.</summary>
    Registry = 2,
}

/// <summary>Cho ClipDeck chiếm Win+V theo một trong hai cách.</summary>
internal sealed class WinVOverride : IDisposable
{
    private const string AdvancedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
    private static readonly IntPtr Marker = (IntPtr)0xC11D;

    private readonly HostWindow _host;
    private readonly Action _trigger;
    private readonly DispatcherQueue _dispatcher = DispatcherQueue.GetForCurrentThread();

    private LowLevelKeyboardProc? _proc;
    private IntPtr _hook;
    private bool _winDown, _swallowV;

    public WinVMode Mode { get; private set; } = WinVMode.Off;

    public WinVOverride(HostWindow host, Action trigger)
    {
        _host = host;
        _trigger = trigger;
        // Explorer khởi động lại: thử đăng ký lại Win+V
        _host.TaskbarRecreated += () => { if (Mode == WinVMode.Registry) RegisterWithRetry(); };
    }

    /// <summary>Áp dụng chế độ. Đổi sang/khỏi Registry sẽ khởi động lại Explorer.</summary>
    public void Apply(WinVMode mode)
    {
        StopHook();
        _host.UnregisterWinV();

        bool regHasV = RegistryHasV();
        switch (mode)
        {
            case WinVMode.Hook:
                if (regHasV && Settings.Current.WinVRegistryApplied) RestoreRegistry();
                StartHook();
                break;

            case WinVMode.Registry:
                if (!regHasV)
                {
                    SetRegistryV(true);
                    Settings.Current.WinVRegistryApplied = true;
                    Settings.Current.Save();
                    RestartExplorer();
                }
                RegisterWithRetry();
                break;

            default:
                if (regHasV && Settings.Current.WinVRegistryApplied) RestoreRegistry();
                break;
        }
        Mode = mode;
    }

    private void RestoreRegistry()
    {
        SetRegistryV(false);
        Settings.Current.WinVRegistryApplied = false;
        Settings.Current.Save();
        RestartExplorer();
    }

    // ---------- Registry ----------

    public static bool RegistryHasV()
    {
        using var key = Registry.CurrentUser.OpenSubKey(AdvancedKey);
        return (key?.GetValue("DisabledHotkeys") as string)?.Contains('V', StringComparison.OrdinalIgnoreCase) == true;
    }

    private static void SetRegistryV(bool disable)
    {
        using var key = Registry.CurrentUser.CreateSubKey(AdvancedKey);
        var current = key.GetValue("DisabledHotkeys") as string ?? "";
        var without = new string(current.Where(c => char.ToUpperInvariant(c) != 'V').ToArray());
        var value = disable ? without + "V" : without;
        if (value.Length == 0) key.DeleteValue("DisabledHotkeys", false);
        else key.SetValue("DisabledHotkeys", value, RegistryValueKind.String);
    }

    private static void RestartExplorer()
    {
        foreach (var p in Process.GetProcessesByName("explorer"))
        {
            try { p.Kill(); } catch { }
        }
        // Windows thường tự bật lại Explorer; nếu sau 2 giây chưa có thì tự bật
        Task.Run(async () =>
        {
            await Task.Delay(2000);
            if (Process.GetProcessesByName("explorer").Length == 0)
                Process.Start(new ProcessStartInfo("explorer.exe") { UseShellExecute = true });
        });
    }

    private void RegisterWithRetry(int attempt = 0)
    {
        if (Mode != WinVMode.Registry && attempt > 0) return;
        if (_host.RegisterWinV() || attempt >= 20) return;
        _dispatcher.TryEnqueue(async () =>
        {
            await Task.Delay(500);
            RegisterWithRetry(attempt + 1);
        });
    }

    /// <summary>Win+V đang thuộc về ClipDeck chưa (để hiện trạng thái trong Cài đặt).</summary>
    public bool IsActive => Mode switch
    {
        WinVMode.Hook => _hook != IntPtr.Zero,
        WinVMode.Registry => _host.WinVRegistered,
        _ => false,
    };

    // ---------- Keyboard hook ----------

    private void StartHook()
    {
        if (_hook != IntPtr.Zero) return;
        _proc = HookProc;
        _hook = SetWindowsHookExW(WH_KEYBOARD_LL, _proc, GetModuleHandleW(null), 0);
    }

    private void StopHook()
    {
        if (_hook == IntPtr.Zero) return;
        UnhookWindowsHookEx(_hook);
        _hook = IntPtr.Zero;
        _winDown = _swallowV = false;
    }

    private IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            var k = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
            if (k.dwExtraInfo != Marker)
            {
                int msg = wParam.ToInt32();
                bool down = msg is 0x100 or 0x104;  // WM_KEYDOWN / WM_SYSKEYDOWN
                bool up = msg is 0x101 or 0x105;    // WM_KEYUP / WM_SYSKEYUP

                if (k.vkCode is 0x5B or 0x5C)        // LWIN / RWIN
                {
                    if (down) _winDown = true;
                    else if (up) _winDown = false;
                }
                else if (k.vkCode == 0x56)           // V
                {
                    if (down && _swallowV) return 1; // auto-repeat khi giữ phím
                    if (up && _swallowV) { _swallowV = false; return 1; }

                    if (down && _winDown && !IsAsyncDown(0x11) && !IsAsyncDown(0x12) && !IsAsyncDown(0x10))
                    {
                        _swallowV = true;
                        SendDummyKey(Marker);        // chặn Start menu khi nhả Win
                        _dispatcher.TryEnqueue(() => _trigger());
                        return 1;                    // nuốt phím, Windows không thấy Win+V
                    }
                }
            }
        }
        return CallNextHookEx(_hook, nCode, wParam, lParam);
    }

    public void Dispose()
    {
        StopHook();
        _host.UnregisterWinV();
    }
}
