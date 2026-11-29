using System.Runtime.InteropServices.WindowsRuntime;
using System.Security.Cryptography;
using System.Text;
using Windows.ApplicationModel.DataTransfer;
using Windows.Graphics.Imaging;
using Windows.Storage;
using Windows.Storage.Streams;

namespace ClipDeck;

/// <summary>Đọc clipboard vào store và ghi một mục ngược lại clipboard.</summary>
internal static class ClipboardService
{
    private const int MaxTextLength = 2_000_000;
    private static long _suppressUntil;

    /// <summary>Đang trong khoảng thời gian ngay sau khi chính app ghi clipboard.</summary>
    public static bool IsSuppressed => Environment.TickCount64 < _suppressUntil;

    private static string Sha(byte[] data) => Convert.ToHexString(SHA256.HashData(data))[..32];
    private static string Sha(string s) => Sha(Encoding.UTF8.GetBytes(s));

    public static async Task<bool> CaptureAsync(ClipStore store, Settings settings)
    {
        DataPackageView view;
        try { view = Clipboard.GetContent(); }
        catch { return false; } // clipboard đang bị app khác giữ

        try
        {
            if (view.Contains(StandardDataFormats.StorageItems))
            {
                if (!settings.CaptureFiles) return false;
                var items = await view.GetStorageItemsAsync();
                if (items.Count == 0) return false;
                var paths = string.Join('\n', items.Select(i => i.Path).Where(p => !string.IsNullOrEmpty(p)));
                if (paths.Length == 0) return false;
                store.Upsert(ClipKind.Files, paths, null, "f:" + Sha(paths));
                return true;
            }

            if (view.Contains(StandardDataFormats.Text))
            {
                var text = await view.GetTextAsync();
                if (string.IsNullOrWhiteSpace(text) || text.Length > MaxTextLength) return false;
                store.Upsert(ClipKind.Text, text, null, "t:" + Sha(text));
                return true;
            }

            if (view.Contains(StandardDataFormats.Bitmap) && settings.CaptureImages)
            {
                var reference = await view.GetBitmapAsync();
                using var src = await reference.OpenReadAsync();
                var decoder = await BitmapDecoder.CreateAsync(src);
                using var bmp = await decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied);

                using var mem = new InMemoryRandomAccessStream();
                var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, mem);
                encoder.SetSoftwareBitmap(bmp);
                await encoder.FlushAsync();

                var bytes = new byte[mem.Size];
                mem.Seek(0);
                await mem.ReadAsync(bytes.AsBuffer(), (uint)bytes.Length, InputStreamOptions.None);

                var hash = Sha(bytes);
                var path = Path.Combine(ClipStore.ImageDir, hash + ".png");
                if (!File.Exists(path)) await File.WriteAllBytesAsync(path, bytes);
                store.Upsert(ClipKind.Image, $"{bmp.PixelWidth}×{bmp.PixelHeight}", path, "i:" + hash);
                return true;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Capture failed: {ex}");
        }
        return false;
    }

    public static async Task<bool> SetAsync(ClipItem item)
    {
        var dp = new DataPackage { RequestedOperation = DataPackageOperation.Copy };
        try
        {
            switch (item.Kind)
            {
                case ClipKind.Text:
                    dp.SetText(item.Text);
                    break;
                case ClipKind.Image:
                    if (item.ImagePath is null || !File.Exists(item.ImagePath)) return false;
                    var file = await StorageFile.GetFileFromPathAsync(item.ImagePath);
                    dp.SetBitmap(RandomAccessStreamReference.CreateFromFile(file));
                    break;
                case ClipKind.Files:
                    var list = new List<IStorageItem>();
                    foreach (var p in item.Text.Split('\n'))
                    {
                        if (File.Exists(p)) list.Add(await StorageFile.GetFileFromPathAsync(p));
                        else if (Directory.Exists(p)) list.Add(await StorageFolder.GetFolderFromPathAsync(p));
                    }
                    if (list.Count == 0) return false;
                    dp.SetStorageItems(list);
                    break;
            }
            _suppressUntil = Environment.TickCount64 + 800;
            Clipboard.SetContent(dp);
            Clipboard.Flush(); // giữ nội dung kể cả khi app thoát
            return true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Set failed: {ex}");
            return false;
        }
    }
}
