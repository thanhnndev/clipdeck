using System.Runtime.InteropServices;
using static ClipDeck.Native;

namespace ClipDeck;

/// <summary>
/// Cửa sổ Win32 ẩn: nhận WM_CLIPBOARDUPDATE, phím tắt toàn cục và sự kiện icon khay.
/// Chạy trên UI thread của WinUI nên các event được gọi trên UI thread.
/// </summary>
internal sealed class HostWindow : IDisposable
{
    private const int HotkeyId = 0xC11D;
    private const uint WM_TRAY = WM_APP + 1;

    private readonly WndProc _proc;   // giữ delegate sống để GC không thu hồi
    private readonly IntPtr _icon;
    private readonly uint _taskbarCreated;
    public IntPtr Handle { get; }
    public string HotkeyText { get; private set; } = "";

    public event Action? ClipboardChanged;
    public event Action? HotkeyPressed;
    public event Action? TrayClicked;
    public event Func<IReadOnlyList<(int id, string text, bool isChecked)>>? BuildMenu;
    public event Action<int>? MenuCommand;

    public HostWindow(string iconPath)
    {
        _proc = Proc;
        var hInst = GetModuleHandleW(null);
        var wc = new WNDCLASSEXW
        {
            cbSize = (uint)Marshal.SizeOf<WNDCLASSEXW>(),
            lpfnWndProc = Marshal.GetFunctionPointerForDelegate(_proc),
            hInstance = hInst,
            lpszClassName = "ClipDeckHostWindow",
        };
        RegisterClassExW(ref wc);
        Handle = CreateWindowExW(0, wc.lpszClassName, "ClipDeckHost", 0x80000000 /* WS_POPUP */,
            0, 0, 0, 0, IntPtr.Zero, IntPtr.Zero, hInst, IntPtr.Zero);

        _taskbarCreated = RegisterWindowMessageW("TaskbarCreated");
        _icon = File.Exists(iconPath)
            ? LoadImageW(IntPtr.Zero, iconPath, 1 /* IMAGE_ICON */, GetSystemMetrics(49), GetSystemMetrics(50), 0x10 /* LR_LOADFROMFILE */)
            : IntPtr.Zero;
        if (_icon == IntPtr.Zero) _icon = LoadIconW(IntPtr.Zero, (IntPtr)32512 /* IDI_APPLICATION */);

        AddClipboardFormatListener(Handle);
        RegisterHotkey();
        AddTrayIcon();
    }

    private uint _mods, _vk;

    private void RegisterHotkey()
    {
        var s = Settings.Current;
        if (Settings.Demo) { HotkeyText = FormatHotkey(s.HotkeyModifiers, s.HotkeyKey); return; }
        if (TryRegister(s.HotkeyModifiers, s.HotkeyKey)) return;
        if (TryRegister(MOD_CONTROL | MOD_ALT, 0x56)) return; // dự phòng Ctrl+Alt+V
        HotkeyText = "(chưa có phím tắt)";
    }

    private bool TryRegister(uint mods, uint vk)
    {
        if (!RegisterHotKey(Handle, HotkeyId, mods | MOD_NOREPEAT, vk)) return false;
        _mods = mods; _vk = vk;
        HotkeyText = FormatHotkey(mods, vk);
        return true;
    }

    // ---------- Win+V (chế độ Registry) ----------

    private const int WinVHotkeyId = 0xC11E;
    public bool WinVRegistered { get; private set; }
    public event Action? TaskbarRecreated;

    public bool RegisterWinV()
    {
        if (WinVRegistered) return true;
        WinVRegistered = RegisterHotKey(Handle, WinVHotkeyId, MOD_WIN | MOD_NOREPEAT, 0x56);
        return WinVRegistered;
    }

    public void UnregisterWinV()
    {
        if (!WinVRegistered) return;
        UnregisterHotKey(Handle, WinVHotkeyId);
        WinVRegistered = false;
    }

    /// <summary>Đổi phím tắt. Nếu tổ hợp mới đã bị dùng thì giữ nguyên tổ hợp cũ và trả về false.</summary>
    public bool TrySetHotkey(uint mods, uint vk)
    {
        if (mods == _mods && vk == _vk) return true;
        uint oldMods = _mods, oldVk = _vk;
        UnregisterHotKey(Handle, HotkeyId);
        bool ok = TryRegister(mods, vk);
        if (!ok && oldVk != 0) TryRegister(oldMods, oldVk);
        var d = TrayData();
        Shell_NotifyIconW(NIM_MODIFY, ref d);
        return ok;
    }

    private NOTIFYICONDATAW TrayData() => new()
    {
        cbSize = (uint)Marshal.SizeOf<NOTIFYICONDATAW>(),
        hWnd = Handle,
        uID = 1,
        uFlags = NIF_MESSAGE | NIF_ICON | NIF_TIP,
        uCallbackMessage = WM_TRAY,
        hIcon = _icon,
        szTip = $"ClipDeck — {HotkeyText}",
        szInfo = "",
        szInfoTitle = "",
    };

    private void AddTrayIcon()
    {
        var d = TrayData();
        Shell_NotifyIconW(NIM_ADD, ref d);
    }

    private void ShowMenu()
    {
        var entries = BuildMenu?.Invoke();
        if (entries is null) return;
        var menu = CreatePopupMenu();
        foreach (var (id, text, isChecked) in entries)
        {
            if (id == 0) AppendMenuW(menu, 0x800 /* MF_SEPARATOR */, UIntPtr.Zero, null);
            else AppendMenuW(menu, isChecked ? 0x8u /* MF_CHECKED */ : 0u, (UIntPtr)id, text);
        }
        GetCursorPos(out var pt);
        SetForegroundWindow(Handle);
        int cmd = TrackPopupMenuEx(menu, 0x100 /* TPM_RETURNCMD */ | 0x2 /* TPM_RIGHTBUTTON */, pt.X, pt.Y, Handle, IntPtr.Zero);
        PostMessageW(Handle, WM_NULL, IntPtr.Zero, IntPtr.Zero);
        DestroyMenu(menu);
        if (cmd != 0) MenuCommand?.Invoke(cmd);
    }

    private IntPtr Proc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        try
        {
            switch (msg)
            {
                case WM_CLIPBOARDUPDATE:
                    ClipboardChanged?.Invoke();
                    return IntPtr.Zero;
                case WM_HOTKEY when wParam.ToInt32() is HotkeyId or WinVHotkeyId:
                    HotkeyPressed?.Invoke();
                    return IntPtr.Zero;
                case WM_TRAY:
                    var mouse = (uint)(lParam.ToInt64() & 0xFFFF);
                    if (mouse == WM_LBUTTONUP) TrayClicked?.Invoke();
                    else if (mouse == WM_RBUTTONUP) ShowMenu();
                    return IntPtr.Zero;
            }
            if (msg == _taskbarCreated && msg != 0) // Explorer khởi động lại
            {
                AddTrayIcon();
                TaskbarRecreated?.Invoke();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
        }
        return DefWindowProcW(hWnd, msg, wParam, lParam);
    }

    public void Dispose()
    {
        var d = TrayData();
        Shell_NotifyIconW(NIM_DELETE, ref d);
        UnregisterHotKey(Handle, HotkeyId);
        RemoveClipboardFormatListener(Handle);
        DestroyWindow(Handle);
    }
}
