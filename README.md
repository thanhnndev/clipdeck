<p align="center">
  <img src="docs/images/icon.png" width="72" alt="ClipDeck" />
</p>

<h1 align="center">ClipDeck</h1>

<p align="center">
  A native, keyboard-first clipboard manager for Windows 11 — fast, lightweight, instant search.
</p>

<p align="center">
  <b>English</b> · <a href="README.vi.md">Tiếng Việt</a>
</p>

<p align="center">
  <a href="https://apps.microsoft.com/detail/9NNN4F3MWNVC?mode=direct"><img src="https://get.microsoft.com/images/en-us%20dark.svg" width="200" alt="Get it from Microsoft" /></a>
</p>

<p align="center">
  <a href="../../releases"><img src="https://img.shields.io/github/v/release/thanhnndev/clipdeck?label=release" alt="Release" /></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-green" alt="MIT" /></a>
</p>

<p align="center">
  <img src="docs/images/en/1-popup-dark.png" width="760" alt="ClipDeck popup with the preview pane (dark theme)" />
</p>

## Why?

The built-in Windows clipboard (Win+V) keeps only 25 items, has no search, and forgets everything on restart. ClipDeck is inspired by Linux clipboard launchers: press a shortcut, type a few letters, hit Enter — done.

## Features

- **Hotkey popup** (`Win+Shift+V`, configurable) — opens right **at your text caret**, or centered on screen
- **Take over Win+V** from the Windows clipboard (optional, two methods — see below)
- **Instant, accent-insensitive search** — `cafe` finds "café", `ca phe` finds "cà phê"
- **Text, links, images, files/folders**; history survives restarts (SQLite)
- **Preview pane**: long text, code (monospace), large images, file lists
- **Pin** favorites — never pruned automatically
- **Paste directly** into the previous app, or copy only (`Shift+Enter`)
- **Private**: skips passwords from Bitwarden, 1Password, KeePassXC…; block any app you like; data never leaves your device
- Fluent design: Mica/Acrylic, light/dark, hidden from the taskbar and Alt+Tab
- **English and Vietnamese** UI — [help translate](CONTRIBUTING.md#translating-clipdeck) into your language

## Screenshots

<table>
  <tr>
    <td><img src="docs/images/en/2-popup-light.png" alt="Light theme · pinned items" /></td>
    <td><img src="docs/images/en/3-search.png" alt="Accent-insensitive search: “cafe” finds “café”" /></td>
  </tr>
  <tr>
    <td align="center"><sub>Light theme · pinned items</sub></td>
    <td align="center"><sub>Accent-insensitive search: “cafe” finds “café”</sub></td>
  </tr>
  <tr>
    <td><img src="docs/images/en/4-images.png" alt="Images with full-size preview" /></td>
    <td><img src="docs/images/en/5-settings-general.png" alt="Settings" /></td>
  </tr>
  <tr>
    <td align="center"><sub>Images with full-size preview</sub></td>
    <td align="center"><sub>Settings</sub></td>
  </tr>
</table>

## Install

**Microsoft Store (recommended):** [get ClipDeck from the Microsoft Store](https://apps.microsoft.com/detail/9NNN4F3MWNVC?mode=direct) — one click, updates itself, no separate .NET install.

**From a release:** download `ClipDeck-0.0.2-win-x64.zip` from [Releases](../../releases), extract it to a folder (e.g. `%LOCALAPPDATA%\Programs\ClipDeck`) and run `ClipDeck.exe`. Turn on *Start with Windows* in Settings if you like.

Requirements: Windows 10 19041+ / Windows 11, x64, [.NET 10 Runtime](https://dotnet.microsoft.com/download/dotnet/10.0). The Windows App SDK is bundled.

**From source:** requires the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
git clone https://github.com/thanhnndev/clipdeck
cd clipdeck
powershell -ExecutionPolicy Bypass -File .\install.ps1   # build + install to %LOCALAPPDATA%\Programs\ClipDeck
```

Or just build: `dotnet build -c Release` (output goes to `%LOCALAPPDATA%\ClipDeckBuild` to avoid the 260-character path limit).

**Microsoft Store package (MSIX):** `.\tools\build-msix.ps1` — see [store/STORE.md](store/STORE.md). The Store build uses a StartupTask for launch-at-login and supports only the keyboard-hook Win+V mode.

## Popup shortcuts

| Key | Action |
|---|---|
| Type | Search (accent-insensitive, multiple words) |
| `↑` `↓` `PgUp` `PgDn` | Select |
| `Enter` | Paste into the active app |
| `Shift+Enter` | Copy only, don't paste |
| `Ctrl+1` … `Ctrl+9` | Quick-paste item 1–9 |
| `Tab` / `Shift+Tab` | Switch tab: All · Text · Images · Files · Pinned |
| `Ctrl+P` | Pin / unpin |
| `Ctrl+Del` | Delete item |
| `Ctrl+E` | Toggle preview pane |
| `Ctrl+,` | Open settings |
| `Esc` | Close |

## Using Win+V for ClipDeck

Windows reserves Win+V for its own clipboard, so apps normally can't register it. ClipDeck offers two methods in **Settings → Use Win+V for ClipDeck**:

| | Keyboard hook (recommended) | Registry |
|---|---|---|
| How | Intercepts Win+V with a low-level keyboard hook before Windows sees it | Adds `DisabledHotkeys = "V"` under `HKCU\…\Explorer\Advanced` and restarts Explorer |
| Changes the system | No | Yes (HKCU only, reversible from Settings) |
| Elevated (admin) app focused | Can't intercept → Windows panel opens | Works |
| After ClipDeck exits | Windows' Win+V works again immediately | Win+V does nothing until you switch back to "Off" |

> Registry mode is still **experimental** and not available in the Store build.

## Data & privacy

See [PRIVACY.md](PRIVACY.md).

- History: `%LOCALAPPDATA%\ClipDeck\history.db` (SQLite), images in `images\`, settings in `settings.json`
- No network access, no telemetry
- Content flagged with `ExcludeClipboardContentFromMonitorProcessing` / `CanIncludeInClipboardHistory = 0` (the standard password managers use) is never stored

## Code layout

| File | Role |
|---|---|
| `HostWindow.cs` | Hidden Win32 window: `WM_CLIPBOARDUPDATE`, global hotkey, tray icon |
| `ClipboardService.cs` | Clipboard read/write (WinRT `DataPackage`) |
| `ClipStore.cs` | SQLite storage, item limit, retention |
| `WinVOverride.cs` | Win+V takeover: keyboard hook or Registry |
| `MainWindow.xaml` | Popup: search, list, preview |
| `SettingsWindow.xaml` | Settings window |
| `Native.cs` | P/Invoke: caret (Win32 + MSAA), SendInput, tray… |
| `Loc.cs`, `Strings/*.json` | UI strings, one JSON file per language |

## Known limitations

- Some apps (Windows Terminal, games or apps that draw their own text) don't expose the caret position → the popup opens centered
- No prebuilt ARM64 binary yet (build from source with `-r win-arm64`)

## License

[MIT](LICENSE)
