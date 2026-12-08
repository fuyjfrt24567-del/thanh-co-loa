using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace CoLoa.Persistence
{
    /// <summary>
    /// Lớp bọc (wrapper) tối giản quanh thư viện C của SQLite (sqlite3.dll) bằng P/Invoke.
    /// Hỗ trợ: mở CSDL, thực thi lệnh có tham số (chống SQL injection), truy vấn trả về các dòng, giao dịch.
    /// </summary>
    public sealed class SqliteDb : IDisposable
    {
        const string Lib = "sqlite3";
        const int SQLITE_OK = 0, SQLITE_ROW = 100, SQLITE_DONE = 101;
        const int SQLITE_INTEGER = 1, SQLITE_FLOAT = 2, SQLITE_TEXT = 3, SQLITE_NULL = 5;
        const int OPEN_READWRITE = 0x2, OPEN_CREATE = 0x4, OPEN_FULLMUTEX = 0x10000;
        static readonly IntPtr SQLITE_TRANSIENT = new(-1);

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_open_v2(byte[] filename, out IntPtr db, int flags, IntPtr vfs);
        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_close_v2(IntPtr db);
        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_prepare_v2(IntPtr db, byte[] sql, int nByte, out IntPtr stmt, IntPtr tail);
        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_step(IntPtr stmt);
        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_finalize(IntPtr stmt);
        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_bind_int64(IntPtr stmt, int index, long value);
        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_bind_double(IntPtr stmt, int index, double value);
        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_bind_text(IntPtr stmt, int index, byte[] value, int n, IntPtr destructor);
        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_bind_null(IntPtr stmt, int index);
        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_column_count(IntPtr stmt);
        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern IntPtr sqlite3_column_name(IntPtr stmt, int col);
        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_column_type(IntPtr stmt, int col);
        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern long sqlite3_column_int64(IntPtr stmt, int col);
        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern double sqlite3_column_double(IntPtr stmt, int col);
        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern IntPtr sqlite3_column_text(IntPtr stmt, int col);
        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_column_bytes(IntPtr stmt, int col);
        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern IntPtr sqlite3_errmsg(IntPtr db);
        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern long sqlite3_last_insert_rowid(IntPtr db);
        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_changes(IntPtr db);
        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_busy_timeout(IntPtr db, int ms);

        IntPtr db;
        public string Path { get; }

        public SqliteDb(string path)
        {
            Path = path;
            int rc = sqlite3_open_v2(Utf8(path), out db, OPEN_READWRITE | OPEN_CREATE | OPEN_FULLMUTEX, IntPtr.Zero);
            if (rc != SQLITE_OK) throw new SqliteException($"Không mở được CSDL '{path}' (mã {rc})");
            sqlite3_busy_timeout(db, 2000);
            Execute("PRAGMA foreign_keys = ON;");
            Execute("PRAGMA journal_mode = WAL;");
        }

        public long LastInsertId => sqlite3_last_insert_rowid(db);

        /// <summary>Thực thi lệnh không trả dữ liệu (INSERT/UPDATE/DELETE/CREATE). Trả về số dòng bị ảnh hưởng.</summary>
        public int Execute(string sql, params object[] args)
        {
            var stmt = Prepare(sql, args);
            try
            {
                int rc;
                while ((rc = sqlite3_step(stmt)) == SQLITE_ROW) { }
                if (rc != SQLITE_DONE) throw Error(sql);
                return sqlite3_changes(db);
            }
            finally { sqlite3_finalize(stmt); }
        }

        /// <summary>Truy vấn SELECT, mỗi dòng là một từ điển tên cột → giá trị.</summary>
        public List<Dictionary<string, object>> Query(string sql, params object[] args)
        {
            var rows = new List<Dictionary<string, object>>();
            var stmt = Prepare(sql, args);
            try
            {
                int cols = sqlite3_column_count(stmt);
                var names = new string[cols];
                for (int i = 0; i < cols; i++) names[i] = Marshal.PtrToStringAnsi(sqlite3_column_name(stmt, i));
                int rc;
                while ((rc = sqlite3_step(stmt)) == SQLITE_ROW)
                {
                    var row = new Dictionary<string, object>(cols);
                    for (int i = 0; i < cols; i++) row[names[i]] = ReadColumn(stmt, i);
                    rows.Add(row);
                }
                if (rc != SQLITE_DONE) throw Error(sql);
            }
            finally { sqlite3_finalize(stmt); }
            return rows;
        }

        public object Scalar(string sql, params object[] args)
        {
            var rows = Query(sql, args);
            if (rows.Count == 0) return null;
            foreach (var v in rows[0].Values) return v;
            return null;
        }

        /// <summary>Chạy một khối lệnh trong giao dịch (transaction): lỗi thì rollback toàn bộ.</summary>
        public void Transaction(Action body)
        {
            Execute("BEGIN;");
            try { body(); Execute("COMMIT;"); }
            catch { Execute("ROLLBACK;"); throw; }
        }

        IntPtr Prepare(string sql, object[] args)
        {
            var bytes = Utf8(sql);
            if (sqlite3_prepare_v2(db, bytes, bytes.Length, out var stmt, IntPtr.Zero) != SQLITE_OK) throw Error(sql);
            for (int i = 0; i < args.Length; i++) Bind(stmt, i + 1, args[i]);
            return stmt;
        }

        static void Bind(IntPtr stmt, int index, object value)
        {
            switch (value)
            {
                case null: sqlite3_bind_null(stmt, index); break;
                case bool b: sqlite3_bind_int64(stmt, index, b ? 1 : 0); break;
                case int i: sqlite3_bind_int64(stmt, index, i); break;
                case long l: sqlite3_bind_int64(stmt, index, l); break;
                case float f: sqlite3_bind_double(stmt, index, f); break;
                case double d: sqlite3_bind_double(stmt, index, d); break;
                default:
                    var s = Encoding.UTF8.GetBytes(value.ToString());
                    sqlite3_bind_text(stmt, index, s, s.Length, SQLITE_TRANSIENT);
                    break;
            }
        }

        static object ReadColumn(IntPtr stmt, int col)
        {
            switch (sqlite3_column_type(stmt, col))
            {
                case SQLITE_INTEGER: return sqlite3_column_int64(stmt, col);
                case SQLITE_FLOAT: return sqlite3_column_double(stmt, col);
                case SQLITE_NULL: return null;
                default:
                    var ptr = sqlite3_column_text(stmt, col);
                    int len = sqlite3_column_bytes(stmt, col);
                    if (ptr == IntPtr.Zero || len == 0) return string.Empty;
                    var buf = new byte[len];
                    Marshal.Copy(ptr, buf, 0, len);
                    return Encoding.UTF8.GetString(buf);
            }
        }

        static byte[] Utf8(string s)
        {
            var b = Encoding.UTF8.GetBytes(s);
            Array.Resize(ref b, b.Length + 1); // kết thúc bằng ký tự null cho C
            return b;
        }

        SqliteException Error(string sql)
        {
            var msg = Marshal.PtrToStringAnsi(sqlite3_errmsg(db));
            return new SqliteException($"{msg}\nSQL: {sql}");
        }

        public void Dispose()
        {
            if (db == IntPtr.Zero) return;
            sqlite3_close_v2(db);
            db = IntPtr.Zero;
        }
    }

    public class SqliteException : Exception
    {
        public SqliteException(string message) : base(message) { }
    }

    /// <summary>Tiện ích đọc giá trị từ dòng kết quả.</summary>
    public static class RowExt
    {
        public static long L(this Dictionary<string, object> r, string k) => r.TryGetValue(k, out var v) && v != null ? Convert.ToInt64(v) : 0;
        public static int I(this Dictionary<string, object> r, string k) => (int)r.L(k);
        public static double D(this Dictionary<string, object> r, string k) => r.TryGetValue(k, out var v) && v != null ? Convert.ToDouble(v) : 0;
        public static string S(this Dictionary<string, object> r, string k) => r.TryGetValue(k, out var v) ? v as string ?? v?.ToString() : null;
    }
}
