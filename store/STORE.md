# Đưa ClipDeck lên Microsoft Store

## 1. Tài khoản & tên app (bạn tự làm, một lần)
1. Đăng ký tài khoản **cá nhân** tại https://storedeveloper.microsoft.com (miễn phí cho cá nhân; cần tài khoản Microsoft và xác minh danh tính).
2. Vào **Partner Center → Apps and games → New product → MSIX or PWA app**, đặt tên **ClipDeck** (nếu đã có người dùng: `ClipDeck Clipboard` hoặc `ClipDeck – Clipboard Manager`).
3. Mở **Product management → Product identity**, ghi lại 3 giá trị:
   - `Package/Identity/Name`
   - `Package/Identity/Publisher`
   - `Package/Properties/PublisherDisplayName`

## 2. Build gói
```powershell
.\tools\build-msix.ps1 -IdentityName "<Name>" -Publisher "<Publisher>" -PublisherDisplayName "<PublisherDisplayName>"
```
Kết quả: `%LOCALAPPDATA%\ClipDeckBuild\msix\...\ClipDeck_<version>_x64.msix`. Không cần ký — Store tự ký.

## 3. Điền submission

### Pricing and availability
- Markets: tất cả · Price: **Free** · Visibility: Public

### Properties
- Category: **Productivity** · Subcategory: (để trống)
- Privacy policy URL: `https://github.com/thanhnndev/clipdeck/blob/main/PRIVACY.md`
- Website: `https://github.com/thanhnndev/clipdeck`
- Support contact: `https://github.com/thanhnndev/clipdeck/issues`
- Product declarations: không thu thập dữ liệu, không quảng cáo

### Age ratings
Làm bảng hỏi IARC: không có nội dung bạo lực/người dùng tương tác/mua bán/chia sẻ vị trí → thường ra **3+ / Everyone**.

### Packages
Kéo file `.msix` vào. Device family: Windows 10/11 Desktop.

### Store listings (Vietnamese + English)

**Mô tả ngắn (vi):**
> Clipboard manager nhanh, gọn cho Windows 11: lưu lịch sử copy, tìm kiếm tức thì không cần gõ dấu, dán bằng một phím.

**Mô tả (vi):**
> ClipDeck lưu mọi thứ bạn copy — văn bản, liên kết, hình ảnh, tệp — và mở ra ngay tại chỗ bạn đang gõ chỉ với một phím tắt. Gõ vài chữ để tìm (không cần gõ dấu), nhấn Enter để dán.
>
> • Mở bằng Win+Shift+V hoặc thay luôn Win+V của Windows
> • Popup hiện ngay dưới con trỏ nhập liệu, hoặc giữa màn hình
> • Tìm kiếm tức thì, hiểu tiếng Việt không dấu
> • Khung xem trước cho văn bản dài, code, hình ảnh
> • Ghim mục hay dùng, dán nhanh Ctrl+1…9
> • Lịch sử giữ nguyên sau khi khởi động lại
> • Tự bỏ qua mật khẩu từ Bitwarden, 1Password, KeePassXC…
> • Giao diện Fluent sáng/tối, nhẹ, chạy nền ở khay hệ thống
>
> Mọi dữ liệu chỉ nằm trên máy bạn. Không quảng cáo, không thu thập dữ liệu. Mã nguồn mở (MIT).

**Short description (en):**
> A fast, keyboard-first clipboard manager for Windows 11. Instant search, preview, pin, and paste with a single key.

**Description (en):**
> ClipDeck keeps everything you copy — text, links, images and files — and brings it up right where you're typing with one shortcut. Type to search, press Enter to paste.
>
> • Open with Win+Shift+V, or replace Windows' own Win+V
> • Popup appears at your text caret, or centered on screen
> • Instant, accent-insensitive search
> • Preview pane for long text, code and images
> • Pin favorites, quick-paste with Ctrl+1…9
> • History survives restarts
> • Skips passwords from Bitwarden, 1Password, KeePassXC and other password managers
> • Native Fluent design with light/dark themes, lives in the system tray
>
> Everything stays on your device. No ads, no tracking. Open source (MIT).

**Features (tối đa 20, mỗi dòng ≤ 200 ký tự):**
- Lịch sử clipboard: văn bản, liên kết, hình ảnh, tệp
- Tìm kiếm tức thì không cần gõ dấu
- Mở tại con trỏ nhập liệu
- Dùng Win+V thay clipboard của Windows
- Khung xem trước, ghim, dán nhanh
- Bỏ qua mật khẩu tự động

**Keywords:** clipboard, clipboard manager, clipboard history, paste, copy, productivity, win+v

**Screenshots** (Desktop, PNG ≥ 1366×768): `docs/images/en/*.png` cho listing English, `docs/images/vi/*.png` cho listing Tiếng Việt (6 ảnh, theo thứ tự tên file)

**Store logo** (tuỳ chọn, 300×300 hoặc 1:1): `docs/images/icon.png`

### Submission options → Restricted capabilities
Store sẽ hỏi lý do dùng `runFullTrust`. Dán:

> ClipDeck is a desktop (Win32) clipboard manager built with WinUI 3 / Windows App SDK. runFullTrust is required to: listen for clipboard changes in the background (AddClipboardFormatListener), register a global hotkey (RegisterHotKey), show a system tray icon (Shell_NotifyIcon), and paste into the previously focused app (SendInput). All data stays on the device; the app makes no network connections.

### Notes for certification
> ClipDeck runs in the system tray after launch (no main window). Press Win+Shift+V to open the clipboard popup, or right-click the tray icon → "Cài đặt…" (Settings). Copy some text first to populate the history. The optional "Use Win+V" setting installs a low-level keyboard hook that only detects Win+V; it is off by default.

## 4. Gửi
Bấm **Submit to the Store**. Kiểm duyệt thường mất từ vài giờ đến 3 ngày làm việc.

## Cập nhật bản mới
Tăng `<Version>` trong `ClipDeck.csproj` → chạy lại `tools\build-msix.ps1` → Partner Center → **Update** → thay gói.
