<p align="center">
  <img src="docs/images/icon.png" width="72" alt="ClipDeck" />
</p>

<h1 align="center">ClipDeck</h1>

<p align="center">
  Clipboard manager native cho Windows 11 — nhanh, gọn, tìm kiếm tức thì.
</p>

<p align="center">
  <a href="README.md">English</a> · <b>Tiếng Việt</b>
</p>

<p align="center">
  <a href="https://apps.microsoft.com/detail/9NNN4F3MWNVC?mode=direct"><img src="https://get.microsoft.com/images/en-us%20dark.svg" width="200" alt="Tải từ Microsoft Store" /></a>
</p>

<p align="center">
  <a href="../../releases"><img src="https://img.shields.io/github/v/release/thanhnndev/clipdeck?label=release" alt="Release" /></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-green" alt="MIT" /></a>
</p>

<p align="center">
  <img src="docs/images/vi/1-popup-dark.png" width="760" alt="Popup ClipDeck với khung xem trước (giao diện tối)" />
</p>

## Vì sao?

Clipboard của Windows (Win+V) chỉ giữ 25 mục, không tìm kiếm được, mất lịch sử khi khởi động lại. ClipDeck lấy cảm hứng từ các clipboard launcher trên Linux: bấm phím tắt, gõ vài chữ, Enter — xong.

## Tính năng

- **Popup bằng phím tắt** (`Win+Shift+V`, đổi được) — mở ngay **dưới dấu nháy nhập liệu** chỗ bạn đang gõ, hoặc giữa màn hình
- **Dùng luôn Win+V** thay cho clipboard của Windows (tuỳ chọn, 2 cách — xem bên dưới)
- **Tìm kiếm tức thì, không cần gõ dấu** — gõ `ca phe` vẫn ra "cà phê"
- **Lưu text, link, hình ảnh, tệp/thư mục**; lịch sử giữ nguyên sau khi khởi động lại (SQLite)
- **Khung xem trước**: text dài, code (font monospace), ảnh cỡ lớn, danh sách file
- **Ghim** mục hay dùng — không bao giờ bị xoá tự động
- **Dán thẳng** vào app trước đó, hoặc chỉ copy (`Shift+Enter`)
- **Riêng tư**: tự bỏ qua mật khẩu từ Bitwarden, 1Password, KeePassXC…; chặn thêm app tuỳ ý; dữ liệu chỉ nằm trên máy
- Giao diện Fluent: Mica/Acrylic, sáng/tối, không hiện trên taskbar hay Alt+Tab
- **Tiếng Việt và tiếng Anh** — [giúp dịch](CONTRIBUTING.md#translating-clipdeck) sang ngôn ngữ của bạn

## Ảnh chụp màn hình

<table>
  <tr>
    <td><img src="docs/images/vi/2-popup-light.png" alt="Giao diện sáng · mục đã ghim" /></td>
    <td><img src="docs/images/vi/3-search.png" alt="Tìm không dấu: “ca phe” ra “cà phê”" /></td>
  </tr>
  <tr>
    <td align="center"><sub>Giao diện sáng · mục đã ghim</sub></td>
    <td align="center"><sub>Tìm không dấu: “ca phe” ra “cà phê”</sub></td>
  </tr>
  <tr>
    <td><img src="docs/images/vi/4-images.png" alt="Hình ảnh với khung xem trước lớn" /></td>
    <td><img src="docs/images/vi/5-settings-general.png" alt="Cài đặt" /></td>
  </tr>
  <tr>
    <td align="center"><sub>Hình ảnh với khung xem trước lớn</sub></td>
    <td align="center"><sub>Cài đặt</sub></td>
  </tr>
</table>

## Cài đặt

**Microsoft Store (khuyên dùng):** [tải ClipDeck từ Microsoft Store](https://apps.microsoft.com/detail/9NNN4F3MWNVC?mode=direct) — cài một chạm, tự cập nhật, không cần cài .NET.

**Từ bản phát hành:** tải `ClipDeck-0.0.2-win-x64.zip` ở [Releases](../../releases), giải nén vào một thư mục (vd. `%LOCALAPPDATA%\Programs\ClipDeck`), chạy `ClipDeck.exe`. Bật *Khởi động cùng Windows* trong Cài đặt nếu muốn.

Yêu cầu: Windows 10 19041+ / Windows 11, x64, [.NET 10 Runtime](https://dotnet.microsoft.com/download/dotnet/10.0). Windows App SDK đã được đóng gói kèm.

**Từ mã nguồn:** cần [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
git clone https://github.com/thanhnndev/clipdeck
cd clipdeck
powershell -ExecutionPolicy Bypass -File .\install.ps1   # build + cài vào %LOCALAPPDATA%\Programs\ClipDeck
```

Hoặc chỉ build: `dotnet build -c Release` (output nằm ở `%LOCALAPPDATA%\ClipDeckBuild` để tránh giới hạn đường dẫn 260 ký tự).

**Gói Microsoft Store (MSIX):** `.\tools\build-msix.ps1` — hướng dẫn trong [store/STORE.md](store/STORE.md). Bản Store dùng StartupTask để khởi động cùng Windows và chỉ hỗ trợ chế độ Win+V bằng keyboard hook.

## Phím tắt trong popup

| Phím | Tác dụng |
|---|---|
| Gõ chữ | Tìm kiếm (không dấu, nhiều từ) |
| `↑` `↓` `PgUp` `PgDn` | Chọn mục |
| `Enter` | Dán vào app đang dùng |
| `Shift+Enter` | Chỉ copy, không dán |
| `Ctrl+1` … `Ctrl+9` | Dán nhanh mục thứ 1–9 |
| `Tab` / `Shift+Tab` | Đổi tab: Tất cả · Văn bản · Hình ảnh · Tệp · Đã ghim |
| `Ctrl+P` | Ghim / bỏ ghim |
| `Ctrl+Del` | Xoá mục |
| `Ctrl+E` | Bật/tắt khung xem trước |
| `Ctrl+,` | Mở cài đặt |
| `Esc` | Đóng |

## Dùng Win+V cho ClipDeck

Windows giữ Win+V cho clipboard riêng nên app thường không đăng ký được. ClipDeck có 2 cách, chọn trong **Cài đặt → Dùng Win+V cho ClipDeck**:

| | Keyboard hook (khuyên dùng) | Registry |
|---|---|---|
| Cách làm | Chặn Win+V bằng low-level keyboard hook trước khi Windows nhận được | Thêm `DisabledHotkeys = "V"` vào `HKCU\…\Explorer\Advanced`, khởi động lại Explorer |
| Sửa hệ thống | Không | Có (chỉ HKCU, gỡ được từ Cài đặt) |
| App chạy quyền Admin | Không chặn được → Win+V mở bảng của Windows | Hoạt động |
| Khi thoát ClipDeck | Win+V của Windows hoạt động lại ngay | Win+V không làm gì cho tới khi chọn lại "Không" |

> Chế độ Registry vẫn còn là **thử nghiệm**, và không có trong bản Store.

## Dữ liệu & riêng tư

Xem [PRIVACY.md](PRIVACY.md).

- Lịch sử: `%LOCALAPPDATA%\ClipDeck\history.db` (SQLite), ảnh trong `images\`, cài đặt trong `settings.json`
- Không có mạng, không telemetry
- Nội dung có cờ `ExcludeClipboardContentFromMonitorProcessing` / `CanIncludeInClipboardHistory = 0` (chuẩn mà các trình quản lý mật khẩu dùng) sẽ không được lưu

## Cấu trúc mã

| File | Vai trò |
|---|---|
| `HostWindow.cs` | Cửa sổ Win32 ẩn: `WM_CLIPBOARDUPDATE`, phím tắt toàn cục, icon khay |
| `ClipboardService.cs` | Đọc/ghi clipboard (WinRT `DataPackage`) |
| `ClipStore.cs` | Lưu trữ SQLite, giới hạn số mục, tự xoá mục cũ |
| `WinVOverride.cs` | Chiếm Win+V: keyboard hook hoặc Registry |
| `MainWindow.xaml` | Popup: tìm kiếm, danh sách, xem trước |
| `SettingsWindow.xaml` | Cửa sổ cài đặt |
| `Native.cs` | P/Invoke: caret (Win32 + MSAA), SendInput, tray… |
| `Loc.cs`, `Strings/*.json` | Chuỗi giao diện, mỗi ngôn ngữ một file JSON |

## Hạn chế đã biết

- Một số app (Windows Terminal, vài game/app vẽ chữ riêng) không cho biết vị trí dấu nháy → popup mở giữa màn hình
- Chưa có bản ARM64 dựng sẵn (build từ mã nguồn với `-r win-arm64`)

## Giấy phép

[MIT](LICENSE)
