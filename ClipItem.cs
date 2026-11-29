using System.Globalization;
using System.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;

namespace ClipDeck;

public enum ClipKind { Text = 0, Image = 1, Files = 2 }

public sealed class ClipItem
{
    public long Id { get; set; }
    public ClipKind Kind { get; set; }
    /// <summary>Text: nội dung. Image: kích thước "WxH". Files: đường dẫn, mỗi dòng một file.</summary>
    public string Text { get; set; } = "";
    public string? ImagePath { get; set; }
    public bool Pinned { get; set; }
    public DateTimeOffset Time { get; set; }

    private string? _searchKey;
    public string SearchKey => _searchKey ??= Normalize(Kind switch
    {
        // tìm được ảnh bằng "image", "hinh anh" và tên trong ngôn ngữ đang dùng
        ClipKind.Image => $"image hinh anh {Loc.T("Item.Image")} {Text}",
        _ => Text,
    });

    public string Preview => Kind switch
    {
        ClipKind.Image => Loc.T("Item.Image"),
        ClipKind.Files => string.Join(", ", Text.Split('\n').Select(Path.GetFileName)),
        _ => Squash(Text, 400),
    };

    public string Meta
    {
        get
        {
            var detail = Kind switch
            {
                ClipKind.Image => Text,
                ClipKind.Files => Loc.P("Item.Entries", Text.Split('\n').Length),
                _ => Loc.P("Item.Chars", Text.Length),
            };
            return $"{TimeAgo(Time)}  ·  {detail}";
        }
    }

    public string Glyph => Kind switch
    {
        ClipKind.Files => "",   // Folder
        _ => LooksLikeUrl(Text) ? "" /* Link */ : "" /* Copy */,
    };

    private ImageSource? _thumb;
    public ImageSource? Thumbnail => Kind == ClipKind.Image && ImagePath is not null && File.Exists(ImagePath)
        ? _thumb ??= new BitmapImage { DecodePixelWidth = 96, UriSource = new Uri(ImagePath) }
        : null;

    public Visibility ImageVisibility => Kind == ClipKind.Image ? Visibility.Visible : Visibility.Collapsed;
    public Visibility GlyphVisibility => Kind == ClipKind.Image ? Visibility.Collapsed : Visibility.Visible;
    public Visibility PinVisibility => Pinned ? Visibility.Visible : Visibility.Collapsed;
    public string? ToolTip => Kind == ClipKind.Image ? null : (Text.Length > 2000 ? Text[..2000] + "…" : Text);

    private static bool LooksLikeUrl(string s) =>
        s.Length < 2048 && !s.Contains(' ') && Uri.TryCreate(s.Trim(), UriKind.Absolute, out var u) &&
        (u.Scheme == "http" || u.Scheme == "https");

    private static string Squash(string s, int max)
    {
        var sb = new StringBuilder(Math.Min(s.Length, max));
        bool space = false;
        foreach (var c in s)
        {
            if (char.IsWhiteSpace(c)) { space = sb.Length > 0; continue; }
            if (space) { sb.Append(' '); space = false; }
            sb.Append(c);
            if (sb.Length >= max) { sb.Append('…'); break; }
        }
        return sb.ToString();
    }

    private static string TimeAgo(DateTimeOffset t)
    {
        var d = DateTimeOffset.Now - t;
        if (d.TotalSeconds < 60) return Loc.T("Time.JustNow");
        if (d.TotalMinutes < 60) return Loc.P("Time.Minutes", (int)d.TotalMinutes);
        if (d.TotalHours < 24) return Loc.P("Time.Hours", (int)d.TotalHours);
        if (d.TotalDays < 7) return Loc.P("Time.Days", (int)d.TotalDays);
        return t.LocalDateTime.ToString("d", Loc.Culture);
    }

    /// <summary>Bỏ dấu tiếng Việt + lowercase để tìm kiếm không cần gõ dấu.</summary>
    public static string Normalize(string s)
    {
        var formD = s.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(formD.Length);
        foreach (var c in formD)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            sb.Append(c == 'đ' ? 'd' : c);
        }
        return sb.ToString();
    }
}
