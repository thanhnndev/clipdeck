using System.Collections.ObjectModel;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Windows.Graphics;
using Windows.System;
using WinRT.Interop;

namespace ClipDeck;

public sealed partial class MainWindow : Window
{
    private const int ListWidthDip = 440, PreviewWidthDip = 380, HeightDip = 560;

    public ObservableCollection<ClipItem> Items { get; } = new();
    public string HotkeyText { get; set; } = "";

    private readonly ClipStore _store;
    private readonly Settings _settings = Settings.Current;
    private readonly IntPtr _hwnd;
    private List<ClipItem> _all = new();
    private IntPtr _prevHwnd;
    private bool _visible, _allowClose;

    public MainWindow(ClipStore store, string iconPath)
    {
        _store = store;
        InitializeComponent();
        _hwnd = WindowNative.GetWindowHandle(this);
        PreviewPane.Visibility = _settings.PreviewOpen ? Visibility.Visible : Visibility.Collapsed;
        ApplyTheme();
        _settings.Changed += () =>
        {
            ApplyTheme();
            PreviewPane.Visibility = _settings.PreviewOpen ? Visibility.Visible : Visibility.Collapsed;
        };

        if (File.Exists(iconPath)) AppWindow.SetIcon(iconPath);
        // demo/ảnh chụp: Mica chỉ lấy màu hình nền, không làm mờ cửa sổ phía sau
        if (Settings.Demo) SystemBackdrop = new Microsoft.UI.Xaml.Media.MicaBackdrop();
        AppWindow.IsShownInSwitchers = false;
        if (AppWindow.Presenter is OverlappedPresenter p)
        {
            p.IsResizable = false;
            p.IsMaximizable = false;
            p.IsMinimizable = false;
            p.IsAlwaysOnTop = true;
            p.SetBorderAndTitleBar(true, false);
        }

        AppWindow.Closing += (_, e) =>
        {
            if (_allowClose) return;
            e.Cancel = true;
            HidePopup();
        };
        Activated += (_, e) =>
        {
            // demo: giữ popup mở khi mất focus để chụp màn hình
            if (e.WindowActivationState == WindowActivationState.Deactivated) { if (!Settings.Demo) HidePopup(); }
            else SearchBox.Focus(FocusState.Programmatic);
        };
    }

    // ---------- hiển thị ----------

    public void Toggle()
    {
        if (_visible) HidePopup(); else ShowPopup();
    }

    public void ShowPopup()
    {
        var fg = Native.GetForegroundWindow();
        if (fg != _hwnd) _prevHwnd = fg;

        _all = _store.GetAll();
        SearchBox.Text = "";
        Filter.SelectedItem = FilterAll;
        ApplyFilter();

        PlaceWindow();
        AppWindow.Show();
        Native.ForceForeground(_hwnd);
        Activate();
        _visible = true;
        SearchBox.Focus(FocusState.Programmatic);
    }

    /// <summary>
    /// Caret: ngay dưới dấu nháy nhập liệu của app đang dùng.
    /// Center (hoặc không tìm được dấu nháy): giữa màn hình chứa app đang dùng.
    /// </summary>
    private void PlaceWindow()
    {
        Native.POINT anchor = default;
        int caretHeight = 0;
        bool atCaret = _settings.Placement == PopupPlacement.Caret
                       && Native.TryGetCaretPos(_prevHwnd, out anchor, out caretHeight);

        if (!atCaret)
        {
            // chọn màn hình theo cửa sổ đang dùng, không có thì theo chuột
            if (_prevHwnd != IntPtr.Zero && Native.GetWindowRect(_prevHwnd, out var r))
                anchor = new Native.POINT { X = (r.Left + r.Right) / 2, Y = (r.Top + r.Bottom) / 2 };
            else
                Native.GetCursorPos(out anchor);
        }

        var scale = Native.ScaleAt(anchor);
        int widthDip = ListWidthDip + (_settings.PreviewOpen ? PreviewWidthDip : 0);
        int w = (int)(widthDip * scale), h = (int)(HeightDip * scale), m = (int)(8 * scale);
        var work = DisplayArea.GetFromPoint(new PointInt32(anchor.X, anchor.Y), DisplayAreaFallback.Nearest).WorkArea;

        int x, y;
        if (atCaret)
        {
            int gap = (int)(6 * scale);
            x = anchor.X - (int)(20 * scale);
            int below = anchor.Y + caretHeight + gap;
            y = below + h <= work.Y + work.Height ? below : anchor.Y - h - gap; // không đủ chỗ thì lật lên trên
        }
        else
        {
            x = work.X + (work.Width - w) / 2;
            y = work.Y + (work.Height - h) / 3; // hơi lệch lên trên, kiểu Spotlight
        }

        x = Math.Clamp(x, work.X + m, Math.Max(work.X + m, work.X + work.Width - w - m));
        y = Math.Clamp(y, work.Y + m, Math.Max(work.Y + m, work.Y + work.Height - h - m));
        AppWindow.MoveAndResize(new RectInt32(x, y, w, h));
    }

    private void ApplyTheme()
    {
        if (Content is FrameworkElement fe)
            fe.RequestedTheme = _settings.Theme switch
            {
                AppTheme.Light => ElementTheme.Light,
                AppTheme.Dark => ElementTheme.Dark,
                _ => ElementTheme.Default,
            };
    }

    private void Settings_Click(object sender, RoutedEventArgs e) => App.Current.OpenSettings();

    private void TogglePreview()
    {
        _settings.PreviewOpen = !_settings.PreviewOpen;
        _settings.Save();
        PreviewPane.Visibility = _settings.PreviewOpen ? Visibility.Visible : Visibility.Collapsed;

        // giữ mép trái, chỉ đổi chiều rộng
        var pos = AppWindow.Position;
        Native.POINT p = new() { X = pos.X, Y = pos.Y };
        var scale = Native.ScaleAt(p);
        int widthDip = ListWidthDip + (_settings.PreviewOpen ? PreviewWidthDip : 0);
        AppWindow.Resize(new SizeInt32((int)(widthDip * scale), AppWindow.Size.Height));
        UpdatePreview();
    }

    public void HidePopup()
    {
        if (!_visible) return;
        _visible = false;
        AppWindow.Hide();
    }

    public void Reload()
    {
        if (!_visible) return;
        _all = _store.GetAll();
        ApplyFilter();
    }

    public void CloseForReal()
    {
        _allowClose = true;
        Close();
    }

    // ---------- lọc ----------

    private void ApplyFilter()
    {
        var q = ClipItem.Normalize(SearchBox.Text.Trim());
        var sel = Filter.SelectedItem;
        IEnumerable<ClipItem> src = _all;

        if (sel == FilterText) src = src.Where(i => i.Kind == ClipKind.Text);
        else if (sel == FilterImage) src = src.Where(i => i.Kind == ClipKind.Image);
        else if (sel == FilterFiles) src = src.Where(i => i.Kind == ClipKind.Files);
        else if (sel == FilterPinned) src = src.Where(i => i.Pinned);

        if (q.Length > 0)
        {
            var words = q.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            src = src.Where(i => words.All(w => i.SearchKey.Contains(w, StringComparison.Ordinal)));
        }

        Items.Clear();
        foreach (var i in src) Items.Add(i);

        bool empty = Items.Count == 0;
        EmptyState.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
        EmptyText.Text = Loc.T(_all.Count == 0 ? "Popup.Empty.NoItems" : "Popup.Empty.NoResults");
        if (!empty) { List.SelectedIndex = 0; List.ScrollIntoView(Items[0]); }
        UpdatePreview();
    }

    // ---------- xem trước ----------

    private void List_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdatePreview();

    private void UpdatePreview()
    {
        if (!_settings.PreviewOpen) return;
        var item = List.SelectedItem as ClipItem;

        PreviewText.Visibility = Visibility.Collapsed;
        PreviewImage.Visibility = Visibility.Collapsed;
        PreviewImage.Source = null;
        PreviewScroll.ChangeView(null, 0, null, true);

        if (item is null)
        {
            PreviewTitle.Text = Loc.T("Preview.Title");
            PreviewMeta.Text = Loc.T("Preview.SelectItem");
            return;
        }

        PreviewMeta.Text = item.Time.LocalDateTime.ToString("g", Loc.Culture)
                         + (item.Pinned ? "  ·  " + Loc.T("Preview.Pinned") : "");
        switch (item.Kind)
        {
            case ClipKind.Image:
                PreviewTitle.Text = $"{Loc.T("Item.Image")}  ·  {item.Text}";
                if (item.ImagePath is not null && File.Exists(item.ImagePath))
                {
                    PreviewImage.Source = new Microsoft.UI.Xaml.Media.Imaging.BitmapImage
                    {
                        DecodePixelWidth = 720,
                        UriSource = new Uri(item.ImagePath),
                    };
                    PreviewImage.Visibility = Visibility.Visible;
                }
                break;

            case ClipKind.Files:
                var paths = item.Text.Split('\n');
                PreviewTitle.Text = Loc.P("Preview.Files", paths.Length);
                ShowPreviewText(string.Join("\n\n", paths), mono: false);
                break;

            default:
                var lines = item.Text.Count(c => c == '\n') + 1;
                PreviewTitle.Text = Loc.T(item.Glyph == "" ? "Preview.Link" : "Preview.Text");
                PreviewMeta.Text += $"  ·  {Loc.P("Item.Chars", item.Text.Length)}, {Loc.P("Item.Lines", lines)}";
                ShowPreviewText(item.Text.Length > 20_000 ? item.Text[..20_000] + "\n…" : item.Text,
                                mono: LooksLikeCode(item.Text));
                break;
        }
    }

    private void ShowPreviewText(string text, bool mono)
    {
        PreviewText.Text = text;
        PreviewText.FontFamily = new Microsoft.UI.Xaml.Media.FontFamily(mono ? "Cascadia Mono, Consolas" : "Segoe UI Variable Text, Segoe UI");
        PreviewText.FontSize = mono ? 12.5 : 14;
        PreviewText.Visibility = Visibility.Visible;
    }

    private static bool LooksLikeCode(string s)
    {
        if (!s.Contains('\n')) return false;
        int symbols = 0;
        foreach (var c in s.AsSpan(0, Math.Min(s.Length, 4000)))
            if (c is '{' or '}' or ';' or '=' or '<' or '>' or '(' or ')') symbols++;
        return symbols >= 6 || s.Contains("\n    ") || s.Contains("\n\t");
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => ApplyFilter();

    private void Filter_SelectionChanged(SelectorBar sender, SelectorBarSelectionChangedEventArgs args)
    {
        ApplyFilter();
        SearchBox.Focus(FocusState.Programmatic);
    }

    // ---------- bàn phím ----------

    private void SearchBox_PreviewKeyDown(object sender, KeyRoutedEventArgs e)
    {
        bool ctrl = Native.IsKeyDown(0x11);
        var cur = List.SelectedItem as ClipItem;

        switch (e.Key)
        {
            case VirtualKey.Down: Move(+1); break;
            case VirtualKey.Up: Move(-1); break;
            case VirtualKey.PageDown: Move(+8); break;
            case VirtualKey.PageUp: Move(-8); break;
            case VirtualKey.Enter when Native.IsKeyDown(0x10): if (cur is not null) Paste(cur, sendKeys: false); break;
            case VirtualKey.Enter: if (cur is not null) Paste(cur); break;
            case VirtualKey.E when ctrl: TogglePreview(); break;
            case (VirtualKey)188 when ctrl: App.Current.OpenSettings(); break; // Ctrl+,
            case VirtualKey.Escape: HidePopup(); break;
            case VirtualKey.Tab: CycleFilter(Native.IsKeyDown(0x10) ? -1 : +1); break;
            case VirtualKey.P when ctrl: if (cur is not null) TogglePin(cur); break;
            case VirtualKey.Delete when ctrl: if (cur is not null) Remove(cur); break;
            case >= VirtualKey.Number1 and <= VirtualKey.Number9 when ctrl:
                int idx = e.Key - VirtualKey.Number1;
                if (idx < Items.Count) Paste(Items[idx]);
                break;
            default: return;
        }
        e.Handled = true;
    }

    private void Root_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Escape) { HidePopup(); e.Handled = true; }
    }

    private void Move(int delta)
    {
        if (Items.Count == 0) return;
        int i = Math.Clamp(List.SelectedIndex + delta, 0, Items.Count - 1);
        List.SelectedIndex = i;
        List.ScrollIntoView(Items[i]);
    }

    private void CycleFilter(int dir)
    {
        var tabs = new[] { FilterAll, FilterText, FilterImage, FilterFiles, FilterPinned };
        int i = Array.IndexOf(tabs, Filter.SelectedItem);
        Filter.SelectedItem = tabs[(i + dir + tabs.Length) % tabs.Length];
    }

    // ---------- chuột ----------

    private void List_ItemClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is ClipItem item) Paste(item);
    }

    private void List_RightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        if ((e.OriginalSource as FrameworkElement)?.DataContext is not ClipItem item) return;
        List.SelectedItem = item;

        var menu = new MenuFlyout();
        var paste = new MenuFlyoutItem { Text = Loc.T("Popup.Menu.Paste"), Icon = new FontIcon { Glyph = "" } };
        paste.Click += (_, _) => Paste(item);
        var pin = new MenuFlyoutItem { Text = Loc.T(item.Pinned ? "Popup.Menu.Unpin" : "Popup.Menu.Pin"), Icon = new FontIcon { Glyph = item.Pinned ? "" : "" } };
        pin.Click += (_, _) => TogglePin(item);
        var del = new MenuFlyoutItem { Text = Loc.T("Popup.Menu.Delete"), Icon = new FontIcon { Glyph = "" } };
        del.Click += (_, _) => Remove(item);
        menu.Items.Add(paste);
        menu.Items.Add(pin);
        menu.Items.Add(new MenuFlyoutSeparator());
        menu.Items.Add(del);
        menu.ShowAt(List, new FlyoutShowOptions { Position = e.GetPosition(List) });
        e.Handled = true;
    }

    // ---------- hành động ----------

    private async void Paste(ClipItem item, bool sendKeys = true)
    {
        var target = _prevHwnd;
        if (!await ClipboardService.SetAsync(item)) return;
        _store.Touch(item.Id);
        HidePopup();
        if (target != IntPtr.Zero && Native.SetForegroundWindow(target) && sendKeys)
        {
            await Task.Delay(60);
            Native.SendCtrlV();
        }
    }

    private void TogglePin(ClipItem item)
    {
        _store.SetPinned(item.Id, !item.Pinned);
        RefreshKeepSelection(item.Id);
    }

    private void Remove(ClipItem item)
    {
        int index = List.SelectedIndex;
        _store.Delete(item.Id);
        _all = _store.GetAll();
        ApplyFilter();
        if (Items.Count > 0) List.SelectedIndex = Math.Min(index, Items.Count - 1);
    }

    private void RefreshKeepSelection(long id)
    {
        _all = _store.GetAll();
        ApplyFilter();
        var again = Items.FirstOrDefault(i => i.Id == id);
        if (again is not null) { List.SelectedItem = again; List.ScrollIntoView(again); }
    }
}
