using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows.Forms;

namespace QingJi
{
    public static class RtfUtil
    {
        public static string PlainRtf(string text)
        {
            using (RichTextBox r = new RichTextBox())
            {
                r.Font = Fonts.Regular(10.5f);
                r.ForeColor = Palette.Ink;
                r.Text = (text ?? "").Replace("\r\n", "\n").Replace("\r", "\n");
                return r.Rtf;
            }
        }

        private static void Append(RichTextBox r, string text, Font font, Color color)
        {
            r.SelectionStart = r.TextLength;
            r.SelectionLength = 0;
            r.SelectionFont = font;
            r.SelectionColor = color;
            r.AppendText(text);
        }

        public static string WelcomeRtf(out string plainText)
        {
            StringBuilder plain = new StringBuilder();
            plain.Append("你好呀，欢迎来到轻记。\n\n");
            plain.Append("这是一个安静、清爽的小角落，用来收好灵感、待办和碎碎念。\n\n");
            plain.Append("你可以这样用它\n");
            plain.Append("•  点击「＋ 新建小窗」，每张便签都是独立的小窗口，可以同时开好几个。\n");
            plain.Append("•  按 Ctrl + Alt + N，随时唤出速记小窗；写完按 Ctrl + Enter 就存好了。\n");
            plain.Append("•  点击「插入图片」，或直接粘贴、拖入图片，把喜欢的画面一起收进来。\n");
            plain.Append("•  所有内容自动存进同级的 data.db 与 images 文件夹，整个文件夹拷走也不丢。\n\n");
            plain.Append("愿每一次轻轻记下，都能被好好记住。");
            plainText = plain.ToString();

            using (RichTextBox r = new RichTextBox())
            {
                r.Font = Fonts.Regular(10.5f);
                r.ForeColor = Palette.Ink;
                r.Text = "";
                Append(r, "你好呀，欢迎来到轻记。", Fonts.Bold(12.5f), Palette.Ink);
                Append(r, "\n\n这是一个安静、清爽的小角落，用来收好灵感、待办和碎碎念。\n\n", Fonts.Regular(10.5f), Palette.Ink);
                Append(r, "你可以这样用它", Fonts.Bold(10.5f), Palette.MintDeep);
                Append(r, "\n", Fonts.Regular(10.5f), Palette.Ink);
                Append(r, "•  点击「＋ 新建小窗」，每张便签都是独立的小窗口，可以同时开好几个。\n", Fonts.Regular(10.5f), Palette.Ink);
                Append(r, "•  按 Ctrl + Alt + N，随时唤出速记小窗；写完按 Ctrl + Enter 就存好了。\n", Fonts.Regular(10.5f), Palette.Ink);
                Append(r, "•  点击「插入图片」，或直接粘贴、拖入图片，把喜欢的画面一起收进来。\n", Fonts.Regular(10.5f), Palette.Ink);
                Append(r, "•  所有内容自动存进同级的 data.db 与 images 文件夹，整个文件夹拷走也不丢。\n\n", Fonts.Regular(10.5f), Palette.Ink);
                Append(r, "愿每一次轻轻记下，都能被好好记住。", Fonts.Regular(10.5f), Palette.MintDeep);
                r.SelectionStart = 0;
                r.SelectionLength = 0;
                return r.Rtf;
            }
        }
    }

    public sealed class DataStore : IDisposable
    {
        public readonly string BaseDir;
        public readonly string DbPath;
        public readonly string ImagesDir;
        private SqliteDb _db;

        public event Action NotesChanged;

        public DataStore(string baseDir)
        {
            BaseDir = Path.GetFullPath(baseDir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            DbPath = Path.Combine(BaseDir, "data.db");
            ImagesDir = Path.Combine(BaseDir, "images");
        }

        public void Initialize()
        {
            try
            {
                Directory.CreateDirectory(ImagesDir);
                _db = new SqliteDb();
                _db.Open(DbPath);
            }
            catch (NotSupportedException) { throw; }
            catch (Exception ex)
            {
                throw new InvalidOperationException("无法创建或打开 data.db。请确认程序所在文件夹可以写入。\n" + ex.Message, ex);
            }
            _db.Exec(
                "PRAGMA foreign_keys = ON;" +
                "PRAGMA journal_mode = DELETE;" +
                "PRAGMA synchronous = FULL;" +
                "CREATE TABLE IF NOT EXISTS notes (" +
                " id TEXT PRIMARY KEY," +
                " title TEXT NOT NULL DEFAULT ''," +
                " content_rtf TEXT NOT NULL DEFAULT ''," +
                " plain_text TEXT NOT NULL DEFAULT ''," +
                " tint INTEGER NOT NULL DEFAULT 0," +
                " pinned INTEGER NOT NULL DEFAULT 0," +
                " always_on_top INTEGER NOT NULL DEFAULT 0," +
                " win_x INTEGER NOT NULL DEFAULT 0," +
                " win_y INTEGER NOT NULL DEFAULT 0," +
                " win_w INTEGER NOT NULL DEFAULT 0," +
                " win_h INTEGER NOT NULL DEFAULT 0," +
                " created_at INTEGER NOT NULL," +
                " updated_at INTEGER NOT NULL" +
                ");" +
                "CREATE TABLE IF NOT EXISTS images (" +
                " id TEXT PRIMARY KEY," +
                " note_id TEXT NOT NULL," +
                " rel_path TEXT NOT NULL," +
                " original_name TEXT NOT NULL DEFAULT ''," +
                " width INTEGER NOT NULL DEFAULT 0," +
                " height INTEGER NOT NULL DEFAULT 0," +
                " created_at INTEGER NOT NULL," +
                " FOREIGN KEY(note_id) REFERENCES notes(id) ON DELETE CASCADE" +
                ");" +
                "CREATE INDEX IF NOT EXISTS idx_images_note ON images(note_id, created_at);" +
                "CREATE TABLE IF NOT EXISTS settings (" +
                " key TEXT PRIMARY KEY," +
                " value TEXT NOT NULL DEFAULT ''" +
                ");" +
                "PRAGMA user_version = 1;");
        }

        private void FireChanged()
        {
            Action h = NotesChanged;
            if (h != null) h();
        }

        private static string NewId(string prefix)
        {
            return prefix + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString() + "_" + Guid.NewGuid().ToString("N").Substring(0, 6);
        }

        private static string NormPlain(string s)
        {
            return (s ?? "").Replace("\r\n", "\n").Replace("\r", "\n");
        }

        // ---------------- Notes ----------------

        private const string MetaCols = "id, title, plain_text, tint, pinned, always_on_top, win_x, win_y, win_w, win_h, created_at, updated_at";

        private static NoteMeta ReadMeta(SqliteDb.Statement s, bool hasRtf)
        {
            NoteMeta m = new NoteMeta();
            m.Id = s.GetString(0);
            m.Title = s.GetString(1);
            m.PlainText = s.GetString(2);
            m.Tint = s.GetInt(3);
            m.Pinned = s.GetBool(4);
            m.AlwaysOnTop = s.GetBool(5);
            m.X = s.GetInt(6);
            m.Y = s.GetInt(7);
            m.W = s.GetInt(8);
            m.H = s.GetInt(9);
            m.CreatedMs = s.GetLong(10);
            m.UpdatedMs = s.GetLong(11);
            if (hasRtf) m.Rtf = s.GetString(12);
            return m;
        }

        public int CountNotes()
        {
            using (SqliteDb.Statement s = _db.Prepare("SELECT COUNT(*) FROM notes"))
            {
                if (s.Step()) return s.GetInt(0);
                return 0;
            }
        }

        public List<NoteMeta> GetAllNotes()
        {
            List<NoteMeta> list = new List<NoteMeta>();
            Dictionary<string, NoteMeta> map = new Dictionary<string, NoteMeta>();
            using (SqliteDb.Statement s = _db.Prepare("SELECT " + MetaCols + " FROM notes ORDER BY pinned DESC, updated_at DESC"))
            {
                while (s.Step())
                {
                    NoteMeta m = ReadMeta(s, false);
                    list.Add(m);
                    map[m.Id] = m;
                }
            }
            using (SqliteDb.Statement s = _db.Prepare("SELECT id, note_id, rel_path, original_name, width, height, created_at FROM images ORDER BY note_id, created_at ASC, id ASC"))
            {
                while (s.Step())
                {
                    ImageRef img = ReadImage(s, 0);
                    NoteMeta m;
                    if (map.TryGetValue(img.NoteId, out m)) m.Images.Add(img);
                }
            }
            return list;
        }

        public NoteMeta GetNote(string id)
        {
            NoteMeta m = null;
            using (SqliteDb.Statement s = _db.Prepare("SELECT " + MetaCols + ", content_rtf FROM notes WHERE id = ?"))
            {
                s.Bind(1, id);
                if (s.Step()) m = ReadMeta(s, true);
            }
            if (m == null) return null;
            m.Images = LoadImages(id);
            return m;
        }

        public List<ImageRef> LoadImages(string noteId)
        {
            List<ImageRef> list = new List<ImageRef>();
            using (SqliteDb.Statement s = _db.Prepare("SELECT id, note_id, rel_path, original_name, width, height, created_at FROM images WHERE note_id = ? ORDER BY created_at ASC, id ASC"))
            {
                s.Bind(1, noteId);
                while (s.Step()) list.Add(ReadImage(s, 0));
            }
            return list;
        }

        private static ImageRef ReadImage(SqliteDb.Statement s, int offset)
        {
            ImageRef img = new ImageRef();
            img.Id = s.GetString(offset + 0);
            img.NoteId = s.GetString(offset + 1);
            img.RelPath = s.GetString(offset + 2);
            img.OriginalName = s.GetString(offset + 3);
            img.Width = s.GetInt(offset + 4);
            img.Height = s.GetInt(offset + 5);
            img.CreatedMs = s.GetLong(offset + 6);
            return img;
        }

        public NoteMeta CreateNote(string explicitTitle, string plainText, string rtf, int tint)
        {
            plainText = NormPlain(plainText);
            if (rtf == null) rtf = RtfUtil.PlainRtf(plainText);
            long now = TextUtil.NowMs();
            NoteMeta m = new NoteMeta();
            m.Id = NewId("n");
            m.PlainText = plainText;
            m.Title = TextUtil.MakeTitle(explicitTitle, plainText, 0);
            m.Rtf = rtf;
            m.Tint = ((tint % Palette.Papers.Length) + Palette.Papers.Length) % Palette.Papers.Length;
            m.Pinned = false;
            m.AlwaysOnTop = false;
            m.CreatedMs = now;
            m.UpdatedMs = now;
            using (SqliteDb.Statement s = _db.Prepare("INSERT INTO notes (id, title, content_rtf, plain_text, tint, pinned, always_on_top, win_x, win_y, win_w, win_h, created_at, updated_at) VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?)"))
            {
                s.Bind(1, m.Id).Bind(2, m.Title).Bind(3, m.Rtf).Bind(4, m.PlainText).Bind(5, (long)m.Tint)
                 .Bind(6, false).Bind(7, false).Bind(8, 0L).Bind(9, 0L).Bind(10, 0L).Bind(11, 0L)
                 .Bind(12, now).Bind(13, now);
                s.Step();
            }
            FireChanged();
            return m;
        }

        public NoteMeta CreateNoteFromPlain(string text, int tint)
        {
            string plain = NormPlain(text);
            string rtf = RtfUtil.PlainRtf(plain);
            return CreateNote("", plain, rtf, tint);
        }

        /// <summary>
        /// Saves content and view state. touchUpdated controls whether updated_at moves to now.
        /// </summary>
        public void SaveNote(NoteMeta m, string rtf, string plainText, string explicitTitle, bool touchUpdated)
        {
            plainText = NormPlain(plainText);
            if (rtf == null) rtf = RtfUtil.PlainRtf(plainText);
            long now = TextUtil.NowMs();
            if (touchUpdated) m.UpdatedMs = now;
            m.PlainText = plainText;
            m.Rtf = rtf;
            m.Title = TextUtil.MakeTitle(explicitTitle, plainText, m.Images.Count);
            using (SqliteDb.Statement s = _db.Prepare(
                "UPDATE notes SET title=?, content_rtf=?, plain_text=?, tint=?, pinned=?, always_on_top=?, win_x=?, win_y=?, win_w=?, win_h=?, updated_at=? WHERE id=?"))
            {
                s.Bind(1, m.Title).Bind(2, m.Rtf).Bind(3, m.PlainText).Bind(4, (long)m.Tint)
                 .Bind(5, m.Pinned).Bind(6, m.AlwaysOnTop)
                 .Bind(7, (long)m.X).Bind(8, (long)m.Y).Bind(9, (long)m.W).Bind(10, (long)m.H)
                 .Bind(11, m.UpdatedMs).Bind(12, m.Id);
                s.Step();
            }
            FireChanged();
        }

        public void SetPinned(string id, bool pinned)
        {
            using (SqliteDb.Statement s = _db.Prepare("UPDATE notes SET pinned=? WHERE id=?"))
            {
                s.Bind(1, pinned).Bind(2, id);
                s.Step();
            }
            FireChanged();
        }

        public void DeleteNote(string id)
        {
            List<string> rels = new List<string>();
            using (SqliteDb.Statement s = _db.Prepare("SELECT rel_path FROM images WHERE note_id=?"))
            {
                s.Bind(1, id);
                while (s.Step()) rels.Add(s.GetString(0));
            }
            _db.Exec("BEGIN IMMEDIATE;");
            try
            {
                using (SqliteDb.Statement s = _db.Prepare("DELETE FROM images WHERE note_id=?")) { s.Bind(1, id); s.Step(); }
                using (SqliteDb.Statement s = _db.Prepare("DELETE FROM notes WHERE id=?")) { s.Bind(1, id); s.Step(); }
                _db.Exec("COMMIT;");
            }
            catch
            {
                try { _db.Exec("ROLLBACK;"); } catch { }
                throw;
            }
            foreach (string rel in rels)
            {
                try { string full = ResolveRelPath(rel); if (File.Exists(full)) File.Delete(full); } catch { }
            }
            try
            {
                string dir = Path.Combine(ImagesDir, id);
                if (Directory.Exists(dir) && Directory.GetFileSystemEntries(dir).Length == 0) Directory.Delete(dir);
            }
            catch { }
            FireChanged();
        }

        // ---------------- Images ----------------

        public ImageRef AddImageFromFile(string noteId, string sourcePath)
        {
            byte[] bytes = File.ReadAllBytes(sourcePath);
            string ext = Path.GetExtension(sourcePath).ToLowerInvariant();
            string name = Path.GetFileName(sourcePath);
            if (!ImageHelper.IsImageExt(ext))
            {
                string sniff = SniffExt(bytes);
                if (sniff == null) throw new InvalidOperationException("不支持的图片格式。");
                ext = sniff;
            }
            return AddImageBytes(noteId, bytes, name, ext);
        }

        private static string SniffExt(byte[] b)
        {
            if (b == null || b.Length < 12) return null;
            if (b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47) return ".png";
            if (b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return ".jpg";
            if (b[0] == 0x47 && b[1] == 0x49 && b[2] == 0x46) return ".gif";
            if (b[0] == 0x42 && b[1] == 0x4D) return ".bmp";
            if ((b[0] == 0x49 && b[1] == 0x49) || (b[0] == 0x4D && b[1] == 0x4D)) return ".tif";
            return null;
        }

        public ImageRef AddImageBytes(string noteId, byte[] bytes, string originalName, string ext)
        {
            ext = (ext ?? "").ToLowerInvariant();
            if (ext == ".jpeg") ext = ".jpg";
            if (!ImageHelper.IsImageExt(ext)) throw new InvalidOperationException("不支持的图片格式。");
            int w, h;
            try
            {
                using (MemoryStream ms = new MemoryStream(bytes))
                using (Image img = Image.FromStream(ms, true, true)) { w = img.Width; h = img.Height; }
            }
            catch { throw new InvalidOperationException("无法读取这张图片，文件可能已损坏。"); }

            string imgId = NewId("i");
            string rel = "images/" + noteId + "/" + imgId + ext;
            string full = ResolveRelPath(rel);
            Directory.CreateDirectory(Path.GetDirectoryName(full));
            File.WriteAllBytes(full, bytes);
            long now = TextUtil.NowMs();
            ImageRef r = new ImageRef();
            r.Id = imgId;
            r.NoteId = noteId;
            r.RelPath = rel;
            r.OriginalName = string.IsNullOrEmpty(originalName) ? ("图片" + ext) : originalName;
            r.Width = w;
            r.Height = h;
            r.CreatedMs = now;
            try
            {
                using (SqliteDb.Statement s = _db.Prepare("INSERT INTO images (id, note_id, rel_path, original_name, width, height, created_at) VALUES (?,?,?,?,?,?,?)"))
                {
                    s.Bind(1, r.Id).Bind(2, r.NoteId).Bind(3, r.RelPath).Bind(4, r.OriginalName)
                     .Bind(5, (long)r.Width).Bind(6, (long)r.Height).Bind(7, r.CreatedMs);
                    s.Step();
                }
            }
            catch
            {
                try { if (File.Exists(full)) File.Delete(full); } catch { }
                throw;
            }
            return r;
        }

        public ImageRef AddImageFromBitmap(string noteId, Image bmp, string originalName)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                bmp.Save(ms, ImageFormat.Png);
                return AddImageBytes(noteId, ms.ToArray(), originalName, ".png");
            }
        }

        public void RemoveImage(ImageRef img)
        {
            using (SqliteDb.Statement s = _db.Prepare("DELETE FROM images WHERE id=?"))
            {
                s.Bind(1, img.Id);
                s.Step();
            }
            try
            {
                string full = ResolveRelPath(img.RelPath);
                if (File.Exists(full)) File.Delete(full);
                string dir = Path.GetDirectoryName(full);
                if (Directory.Exists(dir) && Directory.GetFileSystemEntries(dir).Length == 0) Directory.Delete(dir);
            }
            catch { }
        }

        public string ResolveRelPath(string relPath)
        {
            string rel = (relPath ?? "").Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
            string full = Path.GetFullPath(Path.Combine(BaseDir, rel));
            string root = BaseDir + Path.DirectorySeparatorChar;
            if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("非法的相对路径：" + relPath);
            return full;
        }

        // ---------------- Settings ----------------

        public string GetSetting(string key, string defaultValue)
        {
            using (SqliteDb.Statement s = _db.Prepare("SELECT value FROM settings WHERE key=?"))
            {
                s.Bind(1, key);
                if (s.Step()) return s.GetString(0);
            }
            return defaultValue;
        }

        public void SetSetting(string key, string value)
        {
            using (SqliteDb.Statement s = _db.Prepare("INSERT INTO settings(key, value) VALUES(?, ?) ON CONFLICT(key) DO UPDATE SET value=excluded.value"))
            {
                s.Bind(1, key).Bind(2, value ?? "");
                s.Step();
            }
        }

        // ---------------- Welcome seed ----------------

        public void SeedWelcomeIfEmpty()
        {
            if (CountNotes() > 0) return;
            if (GetSetting("initialized", "") == "1") return;
            string plain;
            string rtf = RtfUtil.WelcomeRtf(out plain);
            long now = TextUtil.NowMs();
            string noteId = "welcome";
            using (SqliteDb.Statement s = _db.Prepare("INSERT INTO notes (id, title, content_rtf, plain_text, tint, pinned, always_on_top, win_x, win_y, win_w, win_h, created_at, updated_at) VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?)"))
            {
                s.Bind(1, noteId).Bind(2, "欢迎来到轻记").Bind(3, rtf).Bind(4, plain).Bind(5, 0L)
                 .Bind(6, false).Bind(7, false).Bind(8, 0L).Bind(9, 0L).Bind(10, 0L).Bind(11, 0L)
                 .Bind(12, now).Bind(13, now);
                s.Step();
            }
            try
            {
                using (Stream st = Assembly.GetExecutingAssembly().GetManifestResourceStream("QingJi.welcome.jpg"))
                {
                    if (st != null)
                    {
                        using (MemoryStream ms = new MemoryStream())
                        {
                            st.CopyTo(ms);
                            AddImageBytes(noteId, ms.ToArray(), "手账时光.jpg", ".jpg");
                        }
                    }
                }
            }
            catch { }
            SetSetting("initialized", "1");
            SetSetting("open_ids", noteId);
            FireChanged();
        }

        public void Dispose()
        {
            if (_db != null) { _db.Dispose(); _db = null; }
        }
    }
}