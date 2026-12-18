using System;
using System.Runtime.InteropServices;
using System.Text;

namespace QingJi
{
    /// <summary>
    /// Thin wrapper over Windows 10/11 built-in winsqlite3.dll (SQLite 3.x).
    /// No external DLLs, no installation, completely portable.
    /// </summary>
    public sealed class SqliteDb : IDisposable
    {
        private const string DLL = "winsqlite3.dll";
        private const int SQLITE_OK = 0;
        private const int SQLITE_ROW = 100;
        private const int SQLITE_DONE = 101;
        private const int SQLITE_OPEN_READWRITE = 0x00000002;
        private const int SQLITE_OPEN_CREATE = 0x00000004;
        private const int SQLITE_OPEN_FULLMUTEX = 0x00010000;
        private static readonly IntPtr SQLITE_TRANSIENT = new IntPtr(-1);

        [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_open_v2(byte[] filename, out IntPtr db, int flags, IntPtr vfs);

        [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_close_v2(IntPtr db);

        [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_busy_timeout(IntPtr db, int ms);

        [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_exec(IntPtr db, byte[] sql, IntPtr callback, IntPtr arg, out IntPtr errmsg);

        [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
        private static extern void sqlite3_free(IntPtr ptr);

        [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr sqlite3_errmsg(IntPtr db);

        [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_prepare_v2(IntPtr db, byte[] sql, int nByte, out IntPtr stmt, IntPtr tail);

        [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_step(IntPtr stmt);

        [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_finalize(IntPtr stmt);

        [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_reset(IntPtr stmt);

        [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_bind_text(IntPtr stmt, int index, byte[] val, int n, IntPtr destructor);

        [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_bind_int64(IntPtr stmt, int index, long val);

        [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr sqlite3_column_text(IntPtr stmt, int col);

        [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_column_bytes(IntPtr stmt, int col);

        [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
        private static extern long sqlite3_column_int64(IntPtr stmt, int col);

        [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
        private static extern int sqlite3_changes(IntPtr db);

        private IntPtr _db;
        private bool _disposed;

        public IntPtr Handle { get { return _db; } }

        public void Open(string path)
        {
            byte[] name = Utf8z(path);
            IntPtr db;
            int rc;
            try { rc = sqlite3_open_v2(name, out db, SQLITE_OPEN_READWRITE | SQLITE_OPEN_CREATE | SQLITE_OPEN_FULLMUTEX, IntPtr.Zero); }
            catch (DllNotFoundException)
            {
                throw new NotSupportedException("当前系统缺少 SQLite 组件（winsqlite3.dll）。请使用 Windows 10 或 Windows 11 打开轻记便签。");
            }
            catch (EntryPointNotFoundException)
            {
                throw new NotSupportedException("当前系统的 SQLite 组件版本不受支持。请使用 Windows 10 或 Windows 11。");
            }
            _db = db;
            if (rc != SQLITE_OK)
            {
                string msg = ErrMsg();
                if (_db != IntPtr.Zero) { sqlite3_close_v2(_db); _db = IntPtr.Zero; }
                throw new InvalidOperationException("无法打开数据库 data.db：" + msg);
            }
            sqlite3_busy_timeout(_db, 5000);
        }

        public void Exec(string sql)
        {
            byte[] bytes = Utf8z(sql);
            IntPtr err;
            int rc = sqlite3_exec(_db, bytes, IntPtr.Zero, IntPtr.Zero, out err);
            if (rc != SQLITE_OK)
            {
                string msg = err != IntPtr.Zero ? PtrToUtf8(err) : ErrMsg();
                if (err != IntPtr.Zero) sqlite3_free(err);
                throw new InvalidOperationException("数据库操作失败 (" + rc + ")：" + msg);
            }
        }

        public Statement Prepare(string sql)
        {
            byte[] bytes = Utf8z(sql);
            IntPtr stmt;
            int rc = sqlite3_prepare_v2(_db, bytes, bytes.Length, out stmt, IntPtr.Zero);
            if (rc != SQLITE_OK) throw new InvalidOperationException("数据库查询失败 (" + rc + ")：" + ErrMsg());
            return new Statement(this, stmt);
        }

        public long LastChanges { get { return sqlite3_changes(_db); } }

        public string ErrMsg()
        {
            if (_db == IntPtr.Zero) return "数据库未打开";
            IntPtr p = sqlite3_errmsg(_db);
            return p == IntPtr.Zero ? "未知错误" : PtrToUtf8(p);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            if (_db != IntPtr.Zero)
            {
                sqlite3_close_v2(_db);
                _db = IntPtr.Zero;
            }
        }

        private static byte[] Utf8z(string s)
        {
            byte[] raw = Encoding.UTF8.GetBytes(s ?? "");
            byte[] z = new byte[raw.Length + 1];
            Buffer.BlockCopy(raw, 0, z, 0, raw.Length);
            return z;
        }

        private static string PtrToUtf8(IntPtr p)
        {
            int len = 0;
            while (Marshal.ReadByte(p, len) != 0) len++;
            byte[] buf = new byte[len];
            Marshal.Copy(p, buf, 0, len);
            return Encoding.UTF8.GetString(buf);
        }

        public sealed class Statement : IDisposable
        {
            private readonly SqliteDb _owner;
            private IntPtr _stmt;
            private bool _disposed;

            internal Statement(SqliteDb owner, IntPtr stmt)
            {
                _owner = owner;
                _stmt = stmt;
            }

            public Statement Bind(int index, string value)
            {
                byte[] data = Encoding.UTF8.GetBytes(value ?? "");
                int rc = sqlite3_bind_text(_stmt, index, data, data.Length, SQLITE_TRANSIENT);
                if (rc != SQLITE_OK) throw new InvalidOperationException("参数绑定失败：" + _owner.ErrMsg());
                return this;
            }

            public Statement Bind(int index, long value)
            {
                int rc = sqlite3_bind_int64(_stmt, index, value);
                if (rc != SQLITE_OK) throw new InvalidOperationException("参数绑定失败：" + _owner.ErrMsg());
                return this;
            }

            public Statement Bind(int index, bool value)
            {
                return Bind(index, value ? 1L : 0L);
            }

            public bool Step()
            {
                int rc = sqlite3_step(_stmt);
                if (rc == SQLITE_ROW) return true;
                if (rc == SQLITE_DONE) return false;
                throw new InvalidOperationException("数据库执行失败 (" + rc + ")：" + _owner.ErrMsg());
            }

            public int ExecuteNonQuery()
            {
                Step();
                return 1;
            }

            public void Reset()
            {
                sqlite3_reset(_stmt);
            }

            public string GetString(int col)
            {
                IntPtr p = sqlite3_column_text(_stmt, col);
                int len = sqlite3_column_bytes(_stmt, col);
                if (p == IntPtr.Zero || len <= 0) return "";
                byte[] buf = new byte[len];
                Marshal.Copy(p, buf, 0, len);
                return Encoding.UTF8.GetString(buf);
            }

            public long GetLong(int col)
            {
                return sqlite3_column_int64(_stmt, col);
            }

            public int GetInt(int col)
            {
                return (int)sqlite3_column_int64(_stmt, col);
            }

            public bool GetBool(int col)
            {
                return sqlite3_column_int64(_stmt, col) != 0;
            }

            public void Dispose()
            {
                if (_disposed) return;
                _disposed = true;
                if (_stmt != IntPtr.Zero)
                {
                    sqlite3_finalize(_stmt);
                    _stmt = IntPtr.Zero;
                }
            }
        }
    }
}