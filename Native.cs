using System.Runtime.InteropServices;

namespace ClipDeck;

internal static class Native
{
    public delegate IntPtr WndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    public const uint WM_NULL = 0x0000;
    public const uint WM_HOTKEY = 0x0312;
    public const uint WM_CLIPBOARDUPDATE = 0x031D;
    public const uint WM_APP = 0x8000;
    public const uint WM_LBUTTONUP = 0x0202;
    public const uint WM_RBUTTONUP = 0x0205;

    public const uint MOD_ALT = 0x1, MOD_CONTROL = 0x2, MOD_SHIFT = 0x4, MOD_WIN = 0x8, MOD_NOREPEAT = 0x4000;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct WNDCLASSEXW
    {
        public uint cbSize;
        public uint style;
        public IntPtr lpfnWndProc;
        public int cbClsExtra;
        public int cbWndExtra;
        public IntPtr hInstance;
        public IntPtr hIcon;
        public IntPtr hCursor;
        public IntPtr hbrBackground;
        public string? lpszMenuName;
        public string lpszClassName;
        public IntPtr hIconSm;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct POINT { public int X; public int Y; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct NOTIFYICONDATAW
    {
        public uint cbSize;
        public IntPtr hWnd;
        public uint uID;
        public uint uFlags;
        public uint uCallbackMessage;
        public IntPtr hIcon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string szTip;
        public uint dwState;
        public uint dwStateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string szInfo;
        public uint uTimeoutOrVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string szInfoTitle;
        public uint dwInfoFlags;
        public Guid guidItem;
        public IntPtr hBalloonIcon;
    }

    public const uint NIM_ADD = 0, NIM_MODIFY = 1, NIM_DELETE = 2;
    public const uint NIF_MESSAGE = 1, NIF_ICON = 2, NIF_TIP = 4;

    [StructLayout(LayoutKind.Sequential)]
    public struct INPUT { public uint type; public InputUnion U; }

    [StructLayout(LayoutKind.Explicit)]
    public struct InputUnion
    {
        [FieldOffset(0)] public MOUSEINPUT mi;
        [FieldOffset(0)] public KEYBDINPUT ki;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct MOUSEINPUT { public int dx; public int dy; public uint mouseData; public uint dwFlags; public uint time; public IntPtr dwExtraInfo; }

    [StructLayout(LayoutKind.Sequential)]
    public struct KEYBDINPUT { public ushort wVk; public ushort wScan; public uint dwFlags; public uint time; public IntPtr dwExtraInfo; }

    public const uint INPUT_KEYBOARD = 1, KEYEVENTF_KEYUP = 0x2;

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern ushort RegisterClassExW(ref WNDCLASSEXW wc);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern IntPtr CreateWindowExW(uint exStyle, string className, string windowName, uint style,
        int x, int y, int w, int h, IntPtr parent, IntPtr menu, IntPtr hInstance, IntPtr param);

    [DllImport("user32.dll")] public static extern IntPtr DefWindowProcW(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] public static extern bool DestroyWindow(IntPtr hWnd);
    [DllImport("user32.dll", SetLastError = true)] public static extern bool AddClipboardFormatListener(IntPtr hWnd);
    [DllImport("user32.dll")] public static extern bool RemoveClipboardFormatListener(IntPtr hWnd);
    [DllImport("user32.dll", SetLastError = true)] public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint mods, uint vk);
    [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT pt);
    [DllImport("user32.dll")] public static extern short GetKeyState(int vk);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern uint RegisterClipboardFormatW(string name);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern uint RegisterWindowMessageW(string name);
    [DllImport("user32.dll")] public static extern bool IsClipboardFormatAvailable(uint format);
    [DllImport("user32.dll")] public static extern bool OpenClipboard(IntPtr hWnd);
    [DllImport("user32.dll")] public static extern bool CloseClipboard();
    [DllImport("user32.dll")] public static extern IntPtr GetClipboardData(uint format);
    [DllImport("user32.dll")] public static extern IntPtr CreatePopupMenu();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool AppendMenuW(IntPtr hMenu, uint flags, UIntPtr id, string? text);
    [DllImport("user32.dll")] public static extern int TrackPopupMenuEx(IntPtr hMenu, uint flags, int x, int y, IntPtr hWnd, IntPtr tpm);
    [DllImport("user32.dll")] public static extern bool DestroyMenu(IntPtr hMenu);
    [DllImport("user32.dll")] public static extern bool PostMessageW(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr LoadImageW(IntPtr hInst, string name, uint type, int cx, int cy, uint flags);
    [DllImport("user32.dll")] public static extern IntPtr LoadIconW(IntPtr hInst, IntPtr name);
    [DllImport("user32.dll")] public static extern int GetSystemMetrics(int index);
    [DllImport("user32.dll")] public static extern uint SendInput(uint count, INPUT[] inputs, int size);
    [DllImport("user32.dll")] public static extern IntPtr MonitorFromPoint(POINT pt, uint flags);

    [DllImport("shcore.dll")] public static extern int GetDpiForMonitor(IntPtr hMon, int type, out uint dpiX, out uint dpiY);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr GetModuleHandleW(string? name);
    [DllImport("kernel32.dll")] public static extern IntPtr GlobalLock(IntPtr h);
    [DllImport("kernel32.dll")] public static extern bool GlobalUnlock(IntPtr h);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] public static extern bool Shell_NotifyIconW(uint msg, ref NOTIFYICONDATAW data);

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    public struct GUITHREADINFO
    {
        public uint cbSize, flags;
        public IntPtr hwndActive, hwndFocus, hwndCapture, hwndMenuOwner, hwndMoveSize, hwndCaret;
        public RECT rcCaret;
    }

    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
    [DllImport("user32.dll")] public static extern bool GetGUIThreadInfo(uint threadId, ref GUITHREADINFO info);
    [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr hWnd, ref POINT pt);

    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

    [DllImport("oleacc.dll")]
    private static extern int AccessibleObjectFromWindow(IntPtr hwnd, uint objId, ref Guid iid,
        [MarshalAs(UnmanagedType.Interface)] out IAccessible? acc);

    /// <summary>IAccessible (MSAA). Chỉ dùng accLocation; các slot trước giữ đúng thứ tự vtable.</summary>
    [ComImport, Guid("618736E0-3C3D-11CF-810C-00AA00389B71"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
    private interface IAccessible
    {
        void _accParent(); void _accChildCount(); void _accChild(); void _accName(); void _accValue();
        void _accDescription(); void _accRole(); void _accState(); void _accHelp(); void _accHelpTopic();
        void _accKeyboardShortcut(); void _accFocus(); void _accSelection(); void _accDefaultAction(); void _accSelect();
        [PreserveSig]
        int accLocation(out int left, out int top, out int width, out int height, [MarshalAs(UnmanagedType.Struct)] object child);
    }

    /// <summary>
    /// Tìm vị trí dấu nháy nhập liệu (toạ độ màn hình) trong cửa sổ đích.
    /// 1) Caret Win32 qua GetGUIThreadInfo — app cổ điển (Notepad, Office, WinForms…).
    /// 2) MSAA OBJID_CARET — Chrome, Edge, VS Code, Electron, nhiều app khác.
    /// </summary>
    public static bool TryGetCaretPos(IntPtr target, out POINT pt, out int height)
    {
        pt = default; height = 0;
        if (target == IntPtr.Zero) return false;

        var info = new GUITHREADINFO { cbSize = (uint)Marshal.SizeOf<GUITHREADINFO>() };
        uint tid = GetWindowThreadProcessId(target, out _);
        if (tid == 0 || !GetGUIThreadInfo(tid, ref info)) return false;

        // 1) caret Win32
        if (info.hwndCaret != IntPtr.Zero)
        {
            var r = info.rcCaret;
            if (r.Right != 0 || r.Bottom != 0)
            {
                pt = new POINT { X = r.Left, Y = r.Top };
                if (ClientToScreen(info.hwndCaret, ref pt))
                {
                    height = Math.Max(0, r.Bottom - r.Top);
                    return true;
                }
            }
        }

        // 2) MSAA caret trên cửa sổ đang giữ focus
        var focus = info.hwndFocus != IntPtr.Zero ? info.hwndFocus : target;
        try
        {
            var iid = new Guid("618736E0-3C3D-11CF-810C-00AA00389B71");
            const uint OBJID_CARET = 0xFFFFFFF8;
            if (AccessibleObjectFromWindow(focus, OBJID_CARET, ref iid, out var acc) == 0 && acc is not null)
            {
                try
                {
                    if (acc.accLocation(out int l, out int t, out int w, out int h, 0) == 0 && (l != 0 || t != 0) && h > 0
                        && IsInsideWindow(target, l, t))
                    {
                        pt = new POINT { X = l, Y = t };
                        height = h;
                        return true;
                    }
                }
                finally { Marshal.ReleaseComObject(acc); }
            }
        }
        catch { /* app không hỗ trợ accessibility */ }
        return false;
    }

    // loại bỏ toạ độ rác (một số app trả caret cũ hoặc 0,0)
    private static bool IsInsideWindow(IntPtr hwnd, int x, int y) =>
        GetWindowRect(hwnd, out var r) && x >= r.Left - 4 && x <= r.Right + 4 && y >= r.Top - 4 && y <= r.Bottom + 4;

    [DllImport("user32.dll")] public static extern IntPtr GetClipboardOwner();

    /// <summary>Tên exe (chữ thường) của tiến trình sở hữu cửa sổ, vd "chrome.exe".</summary>
    public static string? ExeOfWindow(IntPtr hWnd)
    {
        if (hWnd == IntPtr.Zero) return null;
        GetWindowThreadProcessId(hWnd, out uint pid);
        if (pid == 0) return null;
        try
        {
            using var p = System.Diagnostics.Process.GetProcessById((int)pid);
            return p.ProcessName.ToLowerInvariant() + ".exe";
        }
        catch { return null; }
    }

    public static string FormatHotkey(uint mods, uint vk)
    {
        var parts = new List<string>();
        if ((mods & MOD_WIN) != 0) parts.Add("Win");
        if ((mods & MOD_CONTROL) != 0) parts.Add("Ctrl");
        if ((mods & MOD_ALT) != 0) parts.Add("Alt");
        if ((mods & MOD_SHIFT) != 0) parts.Add("Shift");
        parts.Add(KeyName(vk));
        return string.Join('+', parts);
    }

    public static string KeyName(uint vk) => vk switch
    {
        >= 0x30 and <= 0x39 or >= 0x41 and <= 0x5A => ((char)vk).ToString(),
        >= 0x70 and <= 0x7B => $"F{vk - 0x6F}",
        0x20 => "Space",
        0xC0 => "`",
        0x2D => "Insert",
        _ => $"0x{vk:X2}",
    };

    /// <summary>Các phím cho phép chọn làm phím tắt.</summary>
    public static IReadOnlyList<uint> HotkeyKeys { get; } =
        Enumerable.Range(0x41, 26).Concat(Enumerable.Range(0x30, 10)).Concat(Enumerable.Range(0x70, 12))
            .Select(i => (uint)i).Concat(new uint[] { 0x20, 0xC0, 0x2D }).ToList();

    // ---------- Low-level keyboard hook ----------

    public delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    public struct KBDLLHOOKSTRUCT { public uint vkCode, scanCode, flags, time; public IntPtr dwExtraInfo; }

    public const int WH_KEYBOARD_LL = 13;

    [DllImport("user32.dll", SetLastError = true)]
    public static extern IntPtr SetWindowsHookExW(int idHook, LowLevelKeyboardProc fn, IntPtr hMod, uint threadId);
    [DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(IntPtr hHook);
    [DllImport("user32.dll")] public static extern IntPtr CallNextHookEx(IntPtr hHook, int nCode, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vk);

    public static bool IsAsyncDown(int vk) => GetAsyncKeyState(vk) < 0;

    /// <summary>Gửi một phím giả (VK 0xFF) để Windows không mở Start menu khi nhả phím Win.</summary>
    public static void SendDummyKey(IntPtr marker)
    {
        static INPUT Key(bool up, IntPtr m) => new()
        {
            type = INPUT_KEYBOARD,
            U = new InputUnion { ki = new KEYBDINPUT { wVk = 0xFF, dwFlags = up ? KEYEVENTF_KEYUP : 0, dwExtraInfo = m } }
        };
        var inputs = new[] { Key(false, marker), Key(true, marker) };
        SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
    }

    [DllImport("user32.dll")] public static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool attach);
    [DllImport("user32.dll")] public static extern bool BringWindowToTop(IntPtr hWnd);
    [DllImport("kernel32.dll")] public static extern uint GetCurrentThreadId();

    /// <summary>
    /// Đưa cửa sổ lên foreground kể cả khi Windows không cấp quyền (vd. mở từ keyboard hook):
    /// tạm gắn input queue với thread đang foreground rồi SetForegroundWindow.
    /// </summary>
    public static void ForceForeground(IntPtr hWnd)
    {
        var fg = GetForegroundWindow();
        if (fg == hWnd) return;
        uint fgThread = GetWindowThreadProcessId(fg, out _);
        uint me = GetCurrentThreadId();
        if (fgThread != 0 && fgThread != me && AttachThreadInput(me, fgThread, true))
        {
            BringWindowToTop(hWnd);
            SetForegroundWindow(hWnd);
            AttachThreadInput(me, fgThread, false);
        }
        else SetForegroundWindow(hWnd);
    }

    public static bool IsKeyDown(int vk) => GetKeyState(vk) < 0;

    public static double ScaleAt(POINT pt)
    {
        var mon = MonitorFromPoint(pt, 2 /* MONITOR_DEFAULTTONEAREST */);
        return GetDpiForMonitor(mon, 0, out var dpi, out _) == 0 ? dpi / 96.0 : 1.0;
    }

    /// <summary>Gửi Ctrl+V tới cửa sổ đang foreground.</summary>
    public static void SendCtrlV()
    {
        static INPUT Key(ushort vk, bool up) => new()
        {
            type = INPUT_KEYBOARD,
            U = new InputUnion { ki = new KEYBDINPUT { wVk = vk, dwFlags = up ? KEYEVENTF_KEYUP : 0 } }
        };
        const ushort VK_CONTROL = 0x11, VK_V = 0x56;
        var inputs = new[] { Key(VK_CONTROL, false), Key(VK_V, false), Key(VK_V, true), Key(VK_CONTROL, true) };
        SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
    }

    // Các định dạng mà trình quản lý mật khẩu dùng để yêu cầu không lưu lịch sử
    private static readonly uint FmtExclude = RegisterClipboardFormatW("ExcludeClipboardContentFromMonitorProcessing");
    private static readonly uint FmtCanInclude = RegisterClipboardFormatW("CanIncludeInClipboardHistory");
    private static readonly uint FmtViewerIgnore = RegisterClipboardFormatW("Clipboard Viewer Ignore");

    public static bool ClipboardAsksToBeIgnored(IntPtr owner)
    {
        if (IsClipboardFormatAvailable(FmtExclude) || IsClipboardFormatAvailable(FmtViewerIgnore))
            return true;
        if (!IsClipboardFormatAvailable(FmtCanInclude))
            return false;

        for (int i = 0; i < 5; i++)
        {
            if (OpenClipboard(owner))
            {
                try
                {
                    var h = GetClipboardData(FmtCanInclude);
                    if (h == IntPtr.Zero) return false;
                    var p = GlobalLock(h);
                    if (p == IntPtr.Zero) return false;
                    try { return Marshal.ReadInt32(p) == 0; }
                    finally { GlobalUnlock(h); }
                }
                finally { CloseClipboard(); }
            }
            Thread.Sleep(15);
        }
        return true; // không đọc được thì an toàn: bỏ qua
    }
}
