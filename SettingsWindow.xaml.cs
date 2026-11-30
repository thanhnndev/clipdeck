using System.Collections.ObjectModel;
using System.Diagnostics;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Graphics;
using static ClipDeck.Native;

namespace ClipDeck;

public sealed partial class SettingsWindow : Window
{
    private readonly Settings _s = Settings.Current;
    private readonly ObservableCollection<string> _excluded = new();
    private bool _loading = true;

    public SettingsWindow()
    {
        InitializeComponent();
        Title = Loc.T("Settings.WindowTitle");

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(TitleBar);
        var icon = App.Current.IconPath;
        if (File.Exists(icon))
        {
            AppWindow.SetIcon(icon);
            TitleIcon.Source = new BitmapImage(new Uri(icon));
        }

        LoadValues();
        _loading = false;
        _s.Changed += ApplyTheme;
        Closed += (_, _) => _s.Changed -= ApplyTheme;
    }

    public void ShowCentered()
    {
        GetCursorPos(out var pt);
        var scale = ScaleAt(pt);
        int w = (int)(860 * scale), h = (int)(760 * scale);
        var work = DisplayArea.GetFromPoint(new PointInt32(pt.X, pt.Y), DisplayAreaFallback.Nearest).WorkArea;
        w = Math.Min(w, work.Width - 40); h = Math.Min(h, work.Height - 40);
        AppWindow.MoveAndResize(new RectInt32(work.X + (work.Width - w) / 2, work.Y + (work.Height - h) / 2, w, h));
        RefreshHistoryCount();
        Activate();
    }

    private void LoadValues()
    {
        ApplyTheme();

        // phím tắt
        ModCtrl.IsChecked = (_s.HotkeyModifiers & MOD_CONTROL) != 0;
        ModAlt.IsChecked = (_s.HotkeyModifiers & MOD_ALT) != 0;
        ModShift.IsChecked = (_s.HotkeyModifiers & MOD_SHIFT) != 0;
        ModWin.IsChecked = (_s.HotkeyModifiers & MOD_WIN) != 0;
        foreach (var vk in HotkeyKeys) HotkeyKeyBox.Items.Add(new ComboBoxItem { Content = KeyName(vk), Tag = vk });
        HotkeyKeyBox.SelectedItem = HotkeyKeyBox.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (uint)i.Tag == _s.HotkeyKey);
        SetHotkeyStatus(Loc.F("Settings.Hotkey.Current", App.Current.HotkeyText), ok: true);

        WinVBox.SelectedIndex = (int)App.Current.WinVMode;
        UpdateWinVText();

        PlacementBox.SelectedIndex = (int)_s.Placement;
        ThemeBox.SelectedIndex = (int)_s.Theme;
        PreviewSwitch.IsOn = _s.PreviewOpen;
        LoadStartupState();
        if (AppInfo.IsPackaged && WinVBox.Items[2] is ComboBoxItem regItem)
        {
            regItem.IsEnabled = false;
            regItem.Content = Loc.T("Settings.WinV.RegistryStore");
        }

        LoadLanguages();

        MaxItemsBox.Value = _s.MaxItems;
        foreach (var item in RetentionBox.Items.Cast<ComboBoxItem>())
        {
            int days = int.Parse((string)item.Tag);
            item.Content = days == 0 ? Loc.T("Settings.Retention.Never") : Loc.P("Settings.Retention.After", days);
        }
        RetentionBox.SelectedItem = RetentionBox.Items.Cast<ComboBoxItem>()
            .FirstOrDefault(i => int.Parse((string)i.Tag) == _s.RetentionDays) ?? RetentionBox.Items[0];
        ImagesSwitch.IsOn = _s.CaptureImages;
        FilesSwitch.IsOn = _s.CaptureFiles;

        foreach (var a in _s.ExcludedApps) _excluded.Add(a);
        ExcludedList.ItemsSource = _excluded;
        UpdateExcludedEmpty();

        // demo/ảnh chụp: không lộ đường dẫn thật của máy đang chụp
        DataPathText.Text = Settings.Demo ? @"%LOCALAPPDATA%\ClipDeck" : ClipStore.DataDir;
        var ver = typeof(App).Assembly.GetName().Version;
        AboutText.Text = Loc.F("Settings.About", ver?.ToString(3));
        if (Settings.Demo) SystemBackdrop = new Microsoft.UI.Xaml.Media.MicaBackdrop();
    }

    private void ApplyTheme()
    {
        if (Content is FrameworkElement fe)
            fe.RequestedTheme = _s.Theme switch
            {
                AppTheme.Light => ElementTheme.Light,
                AppTheme.Dark => ElementTheme.Dark,
                _ => ElementTheme.Default,
            };
    }

    // ---------- Phím tắt ----------

    private void Hotkey_Changed(object sender, RoutedEventArgs e) => ApplyHotkey();
    private void HotkeyKey_Changed(object sender, SelectionChangedEventArgs e) => ApplyHotkey();

    private void ApplyHotkey()
    {
        if (_loading || HotkeyKeyBox.SelectedItem is not ComboBoxItem keyItem) return;
        uint mods = (ModCtrl.IsChecked == true ? MOD_CONTROL : 0) | (ModAlt.IsChecked == true ? MOD_ALT : 0)
                  | (ModShift.IsChecked == true ? MOD_SHIFT : 0) | (ModWin.IsChecked == true ? MOD_WIN : 0);
        uint vk = (uint)keyItem.Tag;

        if (mods == 0) { SetHotkeyStatus(Loc.T("Settings.Hotkey.NeedModifier"), ok: false); return; }

        var combo = FormatHotkey(mods, vk);
        if (App.Current.TrySetHotkey(mods, vk))
        {
            _s.HotkeyModifiers = mods;
            _s.HotkeyKey = vk;
            _s.Save();
            SetHotkeyStatus(Loc.F("Settings.Hotkey.Current", combo), ok: true);
        }
        else
        {
            SetHotkeyStatus(Loc.F("Settings.Hotkey.Taken", combo, App.Current.HotkeyText), ok: false);
        }
    }

    private void SetHotkeyStatus(string text, bool ok)
    {
        HotkeyStatus.Text = text;
        HotkeyStatus.Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources[
            ok ? "TextFillColorSecondaryBrush" : "SystemFillColorCriticalBrush"];
    }

    // ---------- Win+V ----------

    private async void WinV_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        var current = App.Current.WinVMode;
        var mode = (WinVMode)WinVBox.SelectedIndex;
        if (mode == current) return;

        // vào hoặc ra khỏi chế độ Registry cần khởi động lại Explorer → hỏi trước
        if (mode == WinVMode.Registry || current == WinVMode.Registry)
        {
            var dialog = new ContentDialog
            {
                XamlRoot = Content.XamlRoot,
                Title = Loc.T(mode == WinVMode.Registry ? "Settings.WinV.Disable.Title" : "Settings.WinV.Restore.Title"),
                Content = Loc.T(mode == WinVMode.Registry ? "Settings.WinV.Disable.Body" : "Settings.WinV.Restore.Body"),
                PrimaryButtonText = Loc.T("Common.Continue"),
                CloseButtonText = Loc.T("Common.Cancel"),
                DefaultButton = ContentDialogButton.Primary,
                RequestedTheme = (Content as FrameworkElement)?.RequestedTheme ?? ElementTheme.Default,
            };
            if (await dialog.ShowAsync() != ContentDialogResult.Primary)
            {
                _loading = true;
                WinVBox.SelectedIndex = (int)current;
                _loading = false;
                return;
            }
        }

        App.Current.SetWinVMode(mode);
        UpdateWinVText();
        // chế độ Registry đăng ký Win+V sau khi Explorer bật lại → cập nhật trạng thái thêm lần nữa
        if (mode == WinVMode.Registry)
        {
            await Task.Delay(3500);
            UpdateWinVText();
        }
    }

    private void UpdateWinVText()
    {
        var mode = App.Current.WinVMode;
        WinVDesc.Text = mode switch
        {
            WinVMode.Hook => Loc.T("Settings.WinV.Desc.Hook"),
            WinVMode.Registry => Loc.T("Settings.WinV.Desc.Registry"),
            _ => Loc.F("Settings.WinV.Desc.Off", App.Current.HotkeyText),
        };

        if (mode == WinVMode.Off) { WinVStatus.Visibility = Visibility.Collapsed; return; }
        WinVStatus.Visibility = Visibility.Visible;
        bool active = App.Current.WinVActive;
        WinVStatus.Text = active
            ? Loc.T("Settings.WinV.Status.Active")
            : Loc.T(mode == WinVMode.Registry ? "Settings.WinV.Status.Waiting" : "Settings.WinV.Status.HookFailed");
        WinVStatus.Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources[
            active ? "SystemFillColorSuccessBrush" : "SystemFillColorCautionBrush"];
    }

    // ---------- Chung ----------

    private void Placement_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        _s.Placement = (PopupPlacement)PlacementBox.SelectedIndex;
        _s.Save();
    }

    private void Theme_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        _s.Theme = (AppTheme)ThemeBox.SelectedIndex;
        _s.Save();
    }

    // ---------- Ngôn ngữ ----------

    private void LoadLanguages()
    {
        LanguageBox.Items.Add(new ComboBoxItem { Content = Loc.T("Settings.Language.System"), Tag = "" });
        foreach (var (code, name) in Loc.Available)
            LanguageBox.Items.Add(new ComboBoxItem { Content = name, Tag = code });
        LanguageBox.SelectedItem = LanguageBox.Items.Cast<ComboBoxItem>()
            .FirstOrDefault(i => string.Equals((string)i.Tag, _s.Language, StringComparison.OrdinalIgnoreCase))
            ?? LanguageBox.Items[0];
    }

    private void Language_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || LanguageBox.SelectedItem is not ComboBoxItem item) return;
        _s.Language = (string)item.Tag;
        _s.Save();
        // các cửa sổ đã dựng bằng ngôn ngữ cũ → cần khởi động lại để áp dụng
        LanguagePending.Visibility = Visibility.Visible;
    }

    private void Restart_Click(object sender, RoutedEventArgs e) => App.Current.Restart();

    private void Preview_Toggled(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _s.PreviewOpen = PreviewSwitch.IsOn;
        _s.Save();
    }

    private async void LoadStartupState()
    {
        bool on = await Startup.IsEnabledAsync();
        bool prev = _loading;
        _loading = true;
        StartupSwitch.IsOn = on;
        _loading = prev;
    }

    private async void Startup_Toggled(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        var error = await Startup.SetAsync(StartupSwitch.IsOn);
        if (error is null) return;

        _loading = true;
        StartupSwitch.IsOn = await Startup.IsEnabledAsync();
        _loading = false;
        await new ContentDialog
        {
            XamlRoot = Content.XamlRoot,
            Title = Loc.T("Settings.Startup.ErrorTitle"),
            Content = error,
            CloseButtonText = Loc.T("Common.OK"),
            RequestedTheme = (Content as FrameworkElement)?.RequestedTheme ?? ElementTheme.Default,
        }.ShowAsync();
    }

    // ---------- Lịch sử ----------

    private void MaxItems_Changed(NumberBox sender, NumberBoxValueChangedEventArgs args)
    {
        if (_loading || double.IsNaN(args.NewValue)) return;
        _s.MaxItems = (int)Math.Clamp(args.NewValue, 50, 5000);
        _s.Save();
        RefreshHistoryCount();
    }

    private void Retention_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || RetentionBox.SelectedItem is not ComboBoxItem item) return;
        _s.RetentionDays = int.Parse((string)item.Tag);
        _s.Save();
        RefreshHistoryCount();
    }

    private void Images_Toggled(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _s.CaptureImages = ImagesSwitch.IsOn;
        _s.Save();
    }

    private void Files_Toggled(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _s.CaptureFiles = FilesSwitch.IsOn;
        _s.Save();
    }

    // ---------- Riêng tư ----------

    private void AppSuggest_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        if (args.Reason != AutoSuggestionBoxTextChangeReason.UserInput) return;
        var q = sender.Text.Trim().ToLowerInvariant();
        if (q.Length == 0) { sender.ItemsSource = null; return; }

        // gợi ý từ các app đang có cửa sổ
        sender.ItemsSource = Process.GetProcesses()
            .Where(p => { try { return p.MainWindowHandle != IntPtr.Zero; } catch { return false; } })
            .Select(p => p.ProcessName.ToLowerInvariant() + ".exe")
            .Distinct()
            .Where(n => n.Contains(q) && !_excluded.Contains(n))
            .OrderBy(n => n)
            .Take(8)
            .ToList();
    }

    private void AppSuggest_QuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args) =>
        AddApp(args.ChosenSuggestion as string ?? args.QueryText);

    private void AddApp_Click(object sender, RoutedEventArgs e) => AddApp(AppSuggest.Text);

    private void AddApp(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return;
        var exe = Settings.NormalizeExe(name);
        if (!_excluded.Contains(exe))
        {
            _excluded.Add(exe);
            SaveExcluded();
        }
        AppSuggest.Text = "";
        AppSuggest.ItemsSource = null;
    }

    private void RemoveApp_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is string exe && _excluded.Remove(exe)) SaveExcluded();
    }

    private void SaveExcluded()
    {
        _s.ExcludedApps = _excluded.ToList();
        _s.Save();
        UpdateExcludedEmpty();
    }

    private void UpdateExcludedEmpty() =>
        ExcludedEmpty.Visibility = _excluded.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

    // ---------- Dữ liệu ----------

    private void OpenData_Click(object sender, RoutedEventArgs e) =>
        Process.Start(new ProcessStartInfo("explorer.exe", $"\"{ClipStore.DataDir}\"") { UseShellExecute = true });

    private void ClearConfirm_Click(object sender, RoutedEventArgs e)
    {
        App.Current.ClearHistory();
        ClearFlyout.Hide();
        RefreshHistoryCount();
    }

    private void RefreshHistoryCount()
    {
        var (total, pinned) = App.Current.HistoryCount();
        HistoryCountText.Text = Loc.P("Settings.Clear.Count", total, pinned);
    }
}
