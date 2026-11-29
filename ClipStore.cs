using Microsoft.Data.Sqlite;

namespace ClipDeck;

/// <summary>Lưu lịch sử clipboard vào SQLite tại %LOCALAPPDATA%\ClipDeck.</summary>
public sealed class ClipStore : IDisposable
{
    public int MaxUnpinned { get; set; } = 500;
    public int RetentionDays { get; set; }

    /// <summary>Thư mục dữ liệu; có thể đổi bằng biến môi trường CLIPDECK_DATA (dùng cho demo/test).</summary>
    /// Bản MSIX dùng thư mục LocalState của gói (bị xoá khi gỡ app).
    public static readonly string DataDir =
        Environment.GetEnvironmentVariable("CLIPDECK_DATA") is { Length: > 0 } custom ? custom
        : AppInfo.IsPackaged ? Windows.Storage.ApplicationData.Current.LocalFolder.Path
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ClipDeck");
    public static readonly string ImageDir = Path.Combine(DataDir, "images");

    private readonly SqliteConnection _db;

    public ClipStore()
    {
        Directory.CreateDirectory(ImageDir);
        _db = new SqliteConnection($"Data Source={Path.Combine(DataDir, "history.db")}");
        _db.Open();
        Exec("""
            PRAGMA journal_mode=WAL;
            CREATE TABLE IF NOT EXISTS items(
                id     INTEGER PRIMARY KEY AUTOINCREMENT,
                kind   INTEGER NOT NULL,
                text   TEXT    NOT NULL,
                image  TEXT,
                hash   TEXT    NOT NULL UNIQUE,
                pinned INTEGER NOT NULL DEFAULT 0,
                ts     INTEGER NOT NULL);
            CREATE INDEX IF NOT EXISTS ix_items_ts ON items(ts DESC);
            """);
    }

    private static long Now => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    private int Exec(string sql, params (string name, object? value)[] args)
    {
        using var cmd = _db.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (n, v) in args) cmd.Parameters.AddWithValue(n, v ?? DBNull.Value);
        return cmd.ExecuteNonQuery();
    }

    public void Upsert(ClipKind kind, string text, string? image, string hash)
    {
        Exec("""
            INSERT INTO items(kind, text, image, hash, ts) VALUES($k, $t, $i, $h, $ts)
            ON CONFLICT(hash) DO UPDATE SET ts = excluded.ts;
            """, ("$k", (int)kind), ("$t", text), ("$i", image), ("$h", hash), ("$ts", Now));
        Prune();
    }

    public List<ClipItem> GetAll()
    {
        var list = new List<ClipItem>();
        using var cmd = _db.CreateCommand();
        cmd.CommandText = "SELECT id, kind, text, image, pinned, ts FROM items ORDER BY ts DESC";
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new ClipItem
            {
                Id = r.GetInt64(0),
                Kind = (ClipKind)r.GetInt32(1),
                Text = r.GetString(2),
                ImagePath = r.IsDBNull(3) ? null : r.GetString(3),
                Pinned = r.GetInt32(4) != 0,
                Time = DateTimeOffset.FromUnixTimeMilliseconds(r.GetInt64(5)).ToLocalTime(),
            });
        }
        return list;
    }

    public void Touch(long id) => Exec("UPDATE items SET ts = $ts WHERE id = $id", ("$ts", Now), ("$id", id));

    public void SetPinned(long id, bool pinned) =>
        Exec("UPDATE items SET pinned = $p WHERE id = $id", ("$p", pinned ? 1 : 0), ("$id", id));

    public void Delete(long id) => DeleteWhere("id = $id", ("$id", id));

    public void ClearUnpinned() => DeleteWhere("pinned = 0");

    public int Count(bool pinnedOnly = false)
    {
        using var cmd = _db.CreateCommand();
        cmd.CommandText = pinnedOnly ? "SELECT COUNT(*) FROM items WHERE pinned = 1" : "SELECT COUNT(*) FROM items";
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    /// <summary>Xoá mục chưa ghim vượt giới hạn số lượng hoặc quá hạn lưu.</summary>
    public void Prune()
    {
        DeleteWhere($"id IN (SELECT id FROM items WHERE pinned = 0 ORDER BY ts DESC LIMIT -1 OFFSET {Math.Max(1, MaxUnpinned)})");
        if (RetentionDays > 0)
        {
            long cutoff = DateTimeOffset.UtcNow.AddDays(-RetentionDays).ToUnixTimeMilliseconds();
            DeleteWhere("pinned = 0 AND ts < $cut", ("$cut", cutoff));
        }
    }

    private void DeleteWhere(string where, params (string, object?)[] args)
    {
        var images = new List<string>();
        using (var cmd = _db.CreateCommand())
        {
            cmd.CommandText = $"SELECT image FROM items WHERE image IS NOT NULL AND ({where})";
            foreach (var (n, v) in args) cmd.Parameters.AddWithValue(n, v ?? DBNull.Value);
            using var r = cmd.ExecuteReader();
            while (r.Read()) images.Add(r.GetString(0));
        }
        Exec($"DELETE FROM items WHERE {where}", args);
        foreach (var img in images)
        {
            try { File.Delete(img); } catch { /* file đang bị khoá, bỏ qua */ }
        }
    }

    public void Dispose() => _db.Dispose();
}
