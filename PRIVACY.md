# Chính sách quyền riêng tư — ClipDeck

*Cập nhật: 29/11/2026*

ClipDeck là trình quản lý clipboard chạy hoàn toàn trên máy của bạn.

## Dữ liệu ClipDeck xử lý
- **Nội dung clipboard** (văn bản, liên kết, hình ảnh, đường dẫn tệp) mà bạn copy, để hiển thị lịch sử.
- **Cài đặt** của bạn (phím tắt, giao diện, danh sách app bị bỏ qua…).

## Dữ liệu được lưu ở đâu
Chỉ trên máy của bạn, trong thư mục dữ liệu của ứng dụng (cơ sở dữ liệu SQLite và thư mục ảnh). Bạn có thể xem đường dẫn và xoá lịch sử bất cứ lúc nào trong **Cài đặt → Dữ liệu**. Gỡ ứng dụng (bản Microsoft Store) sẽ xoá toàn bộ dữ liệu này.

## ClipDeck KHÔNG làm gì
- Không gửi bất kỳ dữ liệu nào qua mạng. Ứng dụng không kết nối Internet.
- Không có quảng cáo, không thu thập số liệu sử dụng (telemetry), không theo dõi.
- Không chia sẻ dữ liệu với bên thứ ba.

## Bảo vệ thông tin nhạy cảm
- Nội dung do trình quản lý mật khẩu đánh dấu là không lưu lịch sử (chuẩn `ExcludeClipboardContentFromMonitorProcessing` / `CanIncludeInClipboardHistory`) sẽ không được lưu.
- Bạn có thể chặn thêm ứng dụng bất kỳ trong **Cài đặt → Riêng tư**.

## Quyền đặc biệt
- **Keyboard hook** (tuỳ chọn, chỉ khi bạn bật "Dùng Win+V cho ClipDeck"): chỉ dùng để nhận biết tổ hợp phím Win+V. ClipDeck không ghi lại hay lưu bất kỳ phím nào khác.

## Liên hệ
Mở issue tại https://github.com/thanhnndev/clipdeck/issues

---

# Privacy Policy — ClipDeck (English)

ClipDeck runs entirely on your device. It stores the clipboard items you copy (text, links, images, file paths) and your settings **locally only**. ClipDeck makes no network connections, contains no ads, analytics or telemetry, and shares no data with anyone. Content marked as sensitive by password managers is never stored. The optional Win+V keyboard hook only detects that key combination and records no keystrokes. You can clear your history at any time in Settings; uninstalling the Store version removes all data. Contact: https://github.com/thanhnndev/clipdeck/issues
