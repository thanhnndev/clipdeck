using System.Text.Json;
using System.Text.Json.Serialization;

namespace ClipDeck;

/// <summary>Caret: tại dấu nháy nhập liệu (không tìm được thì ra giữa màn hình). Center: giữa màn hình.</summary>
public enum PopupPlacement { Caret = 0, Center = 1 }
public enum AppTheme { System = 0, Light = 1, Dark = 2 }

/// <summary>Cài đặt người dùng, lưu ở %LOCALAPPDATA%\ClipDeck\settings.json.</summary>
public sealed class Settings
{
    public static Settings Current { get; } = Load();

    /// <summary>Chế độ demo (biến môi trường CLIPDECK_DEMO=1): dùng cho ảnh chụp màn hình.</summary>
    public static bool Demo => Environment.GetEnvironmentVariable("CLIPDECK_DEMO") == "1";

    /// <summary>Phát ra sau mỗi lần Save().</summary>
    public event Action? Changed;

    // Chung
    public uint HotkeyModifiers { get; set; } = Native.MOD_WIN | Native.MOD_SHIFT;
    public uint HotkeyKey { get; set; } = 0x56; // V
    public PopupPlacement Placement { get; set; } = PopupPlacement.Caret;
    public AppTheme Theme { get; set; } = AppTheme.System;
    /// <summary>Mã ngôn ngữ giao diện ("en", "vi"…); rỗng = theo Windows.</summary>
    public string Language { get; set; } = "";
    public bool PreviewOpen { get; set; } = true;
    public WinVMode WinV { get; set; } = WinVMode.Off;
    /// <summary>ClipDeck đã tự thêm "V" vào DisabledHotkeys (để biết mà gỡ ra).</summary>
    public bool WinVRegistryApplied { get; set; }

    // Lịch sử
    public int MaxItems { get; set; } = 500;
    public int RetentionDays { get; set; } = 0; // 0 = giữ mãi
    public bool CaptureImages { get; set; } = true;
    public bool CaptureFiles { get; set; } = true;

    // Riêng tư: tên file exe (chữ thường), vd "keepassxc.exe"
    public List<string> ExcludedApps { get; set; } = new();

    [JsonIgnore]
    private static string FilePath => Path.Combine(ClipStore.DataDir, "settings.json");
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    private static Settings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new();
        }
        catch { /* file hỏng thì dùng mặc định */ }
        return new();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(ClipStore.DataDir);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, Json));
        }
        catch { /* không quan trọng */ }
        Changed?.Invoke();
    }

    public bool IsExcluded(string? exe) =>
        exe is not null && ExcludedApps.Contains(exe, StringComparer.OrdinalIgnoreCase);

    public static string NormalizeExe(string name)
    {
        name = name.Trim().ToLowerInvariant();
        return name.EndsWith(".exe") ? name : name + ".exe";
    }
}
