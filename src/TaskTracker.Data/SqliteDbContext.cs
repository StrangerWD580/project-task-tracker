using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using TaskTracker.Core.Domain;

namespace TaskTracker.Data
{
    /// <summary>
    /// Потокобезопасный контекст доступа к реляционной базе данных SQLite.
    /// Выполняет параметризованные запросы, транзакции и отображение строк.
    /// </summary>
    public class SqliteDbContext : IDisposable
    {
        private IntPtr _db;
        private readonly object _sync = new object();
        public string DatabasePath { get; }

        public SqliteDbContext(string databasePath)
        {
            DatabasePath = databasePath;
            var dir = Path.GetDirectoryName(databasePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            int rc = SqliteNative.sqlite3_open(SqliteNative.ToUtf8NullTerminated(databasePath), out _db);
            if (rc != SqliteNative.SQLITE_OK)
            {
                string err = SqliteNative.GetErrorMessage(_db);
                if (_db != IntPtr.Zero)
                {
                    SqliteNative.sqlite3_close(_db);
                    _db = IntPtr.Zero;
                }
                throw new InvalidOperationException("Не удалось открыть БД SQLite: " + err);
            }

            ExecuteScript("PRAGMA foreign_keys = ON; PRAGMA busy_timeout = 5000;");
        }

        public static string GetEngineVersion()
        {
            return SqliteNative.FromUtf8Ptr(SqliteNative.sqlite3_libversion());
        }

        public void ExecuteScript(string sql)
        {
            lock (_sync)
            {
                int rc = SqliteNative.sqlite3_exec(_db, SqliteNative.ToUtf8NullTerminated(sql), IntPtr.Zero, IntPtr.Zero, out IntPtr errPtr);
                if (rc != SqliteNative.SQLITE_OK)
                {
                    string err = errPtr != IntPtr.Zero ? SqliteNative.FromUtf8Ptr(errPtr) : SqliteNative.GetErrorMessage(_db);
                    if (errPtr != IntPtr.Zero) SqliteNative.sqlite3_free(errPtr);
                    throw new DomainException("Ошибка выполнения SQL-скрипта: " + err, "DB_ERROR");
                }
            }
        }

        public long ExecuteNonQuery(string sql, params object[] parameters)
        {
            lock (_sync)
            {
                IntPtr stmt = PrepareAndBind(sql, parameters);
                try
                {
                    int rc = SqliteNative.sqlite3_step(stmt);
                    if (rc != SqliteNative.SQLITE_DONE && rc != SqliteNative.SQLITE_ROW)
                    {
                        throw new DomainException(SqliteNative.GetErrorMessage(_db), "DB_CONSTRAINT");
                    }
                    return SqliteNative.sqlite3_last_insert_rowid(_db);
                }
                finally
                {
                    SqliteNative.sqlite3_finalize(stmt);
                }
            }
        }

        public object ExecuteScalar(string sql, params object[] parameters)
        {
            lock (_sync)
            {
                IntPtr stmt = PrepareAndBind(sql, parameters);
                try
                {
                    int rc = SqliteNative.sqlite3_step(stmt);
                    if (rc == SqliteNative.SQLITE_ROW)
                    {
                        return ReadColumn(stmt, 0);
                    }
                    if (rc == SqliteNative.SQLITE_DONE) return null;
                    throw new DomainException(SqliteNative.GetErrorMessage(_db), "DB_ERROR");
                }
                finally
                {
                    SqliteNative.sqlite3_finalize(stmt);
                }
            }
        }

        public List<Dictionary<string, object>> Query(string sql, params object[] parameters)
        {
            lock (_sync)
            {
                var rows = new List<Dictionary<string, object>>();
                IntPtr stmt = PrepareAndBind(sql, parameters);
                try
                {
                    int colCount = SqliteNative.sqlite3_column_count(stmt);
                    var colNames = new string[colCount];
                    for (int i = 0; i < colCount; i++)
                    {
                        colNames[i] = SqliteNative.FromUtf8Ptr(SqliteNative.sqlite3_column_name(stmt, i));
                    }

                    while (true)
                    {
                        int rc = SqliteNative.sqlite3_step(stmt);
                        if (rc == SqliteNative.SQLITE_ROW)
                        {
                            var row = new Dictionary<string, object>(colCount, StringComparer.OrdinalIgnoreCase);
                            for (int i = 0; i < colCount; i++)
                            {
                                row[colNames[i]] = ReadColumn(stmt, i);
                            }
                            rows.Add(row);
                        }
                        else if (rc == SqliteNative.SQLITE_DONE)
                        {
                            break;
                        }
                        else
                        {
                            throw new DomainException(SqliteNative.GetErrorMessage(_db), "DB_ERROR");
                        }
                    }
                }
                finally
                {
                    SqliteNative.sqlite3_finalize(stmt);
                }
                return rows;
            }
        }

        public T InTransaction<T>(Func<T> action)
        {
            lock (_sync)
            {
                ExecuteScript("BEGIN IMMEDIATE;");
                try
                {
                    T res = action();
                    ExecuteScript("COMMIT;");
                    return res;
                }
                catch
                {
                    try { ExecuteScript("ROLLBACK;"); } catch { }
                    throw;
                }
            }
        }

        private IntPtr PrepareAndBind(string sql, object[] parameters)
        {
            byte[] sqlBytes = Encoding.UTF8.GetBytes(sql);
            int rc = SqliteNative.sqlite3_prepare_v2(_db, sqlBytes, sqlBytes.Length, out IntPtr stmt, out _);
            if (rc != SqliteNative.SQLITE_OK)
            {
                throw new DomainException("Ошибка подготовки SQL: " + SqliteNative.GetErrorMessage(_db), "DB_PREPARE");
            }

            if (parameters != null)
            {
                for (int i = 0; i < parameters.Length; i++)
                {
                    int idx = i + 1;
                    object val = parameters[i];
                    if (val == null || val == DBNull.Value)
                    {
                        SqliteNative.sqlite3_bind_null(stmt, idx);
                    }
                    else if (val is int iv)
                    {
                        SqliteNative.sqlite3_bind_int(stmt, idx, iv);
                    }
                    else if (val is long lv)
                    {
                        SqliteNative.sqlite3_bind_int64(stmt, idx, lv);
                    }
                    else if (val is bool bv)
                    {
                        SqliteNative.sqlite3_bind_int(stmt, idx, bv ? 1 : 0);
                    }
                    else if (val is DateTime dt)
                    {
                        byte[] dtBytes = Encoding.UTF8.GetBytes(dt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
                        SqliteNative.sqlite3_bind_text(stmt, idx, dtBytes, dtBytes.Length, SqliteNative.SQLITE_TRANSIENT);
                    }
                    else
                    {
                        byte[] txtBytes = Encoding.UTF8.GetBytes(Convert.ToString(val, CultureInfo.InvariantCulture));
                        SqliteNative.sqlite3_bind_text(stmt, idx, txtBytes, txtBytes.Length, SqliteNative.SQLITE_TRANSIENT);
                    }
                }
            }
            return stmt;
        }

        private static object ReadColumn(IntPtr stmt, int col)
        {
            int type = SqliteNative.sqlite3_column_type(stmt, col);
            if (type == SqliteNative.SQLITE_NULL) return null;
            if (type == 1) return SqliteNative.sqlite3_column_int64(stmt, col); // SQLITE_INTEGER
            IntPtr ptr = SqliteNative.sqlite3_column_text(stmt, col);
            int len = SqliteNative.sqlite3_column_bytes(stmt, col);
            return SqliteNative.FromUtf8Ptr(ptr, len);
        }

        public static int ToInt(object val) => val == null ? 0 : Convert.ToInt32(val, CultureInfo.InvariantCulture);
        public static long ToLong(object val) => val == null ? 0L : Convert.ToInt64(val, CultureInfo.InvariantCulture);
        public static string ToStr(object val) => val == null ? string.Empty : Convert.ToString(val, CultureInfo.InvariantCulture);

        public static DateTime ToDate(object val)
        {
            string s = ToStr(val);
            if (DateTime.TryParseExact(s, new[] { "yyyy-MM-dd", "yyyy-MM-dd HH:mm:ss" },
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
            {
                return dt;
            }
            return DateTime.TryParse(s, out dt) ? dt : DateTime.Today;
        }

        public void Dispose()
        {
            lock (_sync)
            {
                if (_db != IntPtr.Zero)
                {
                    SqliteNative.sqlite3_close(_db);
                    _db = IntPtr.Zero;
                }
            }
        }
    }
}
