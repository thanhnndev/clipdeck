using Microsoft.Win32;
using Windows.ApplicationModel;

namespace ClipDeck;

internal static class AppInfo
{
    /// <summary>Đang chạy dạng gói MSIX (bản Microsoft Store) hay bản giải nén thường.</summary>
    public static bool IsPackaged { get; } = DetectPackaged();

    private static bool DetectPackaged()
    {
        try { return Package.Current is not null; }
        catch { return false; }
    }
}

/// <summary>Khởi động cùng Windows: StartupTask cho bản MSIX, khoá Run trong HKCU cho bản thường.</summary>
internal static class Startup
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string TaskId = "ClipDeckStartup"; // khớp với Package.appxmanifest

    public static async Task<bool> IsEnabledAsync()
    {
        if (AppInfo.IsPackaged)
        {
            var task = await StartupTask.GetAsync(TaskId);
            return task.State is StartupTaskState.Enabled or StartupTaskState.EnabledByPolicy;
        }
        return Registry.CurrentUser.OpenSubKey(RunKey)?.GetValue("ClipDeck") is not null;
    }

    /// <summary>Bật/tắt. Trả về thông báo lỗi nếu Windows không cho đổi.</summary>
    public static async Task<string?> SetAsync(bool enable)
    {
        if (AppInfo.IsPackaged)
        {
            var task = await StartupTask.GetAsync(TaskId);
            if (!enable) { task.Disable(); return null; }
            var state = await task.RequestEnableAsync();
            return state switch
            {
                StartupTaskState.Enabled or StartupTaskState.EnabledByPolicy => null,
                StartupTaskState.DisabledByUser => "Bạn đã tắt ClipDeck trong Task Manager → Startup apps. Hãy bật lại ở đó.",
                _ => "Chính sách của máy không cho phép khởi động cùng Windows.",
            };
        }

        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (enable) key.SetValue("ClipDeck", $"\"{Environment.ProcessPath}\"");
        else key.DeleteValue("ClipDeck", false);
        return null;
    }

    /// <summary>Bản thường: nếu đã bật thì cập nhật đường dẫn theo exe đang chạy (vd. sau khi cài lại).</summary>
    public static void RefreshRunPath()
    {
        if (AppInfo.IsPackaged) return;
        using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
        if (key?.GetValue("ClipDeck") is not null) key.SetValue("ClipDeck", $"\"{Environment.ProcessPath}\"");
    }
}
