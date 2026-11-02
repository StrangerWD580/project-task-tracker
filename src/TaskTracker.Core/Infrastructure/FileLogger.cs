using System;
using System.IO;
using System.Text;

namespace TaskTracker.Core.Infrastructure
{
    public enum LogLevel
    {
        DEBUG,
        INFO,
        WARN,
        ERROR
    }

    public interface IAppLogger
    {
        void Log(LogLevel level, string source, string message);
        void Debug(string source, string message);
        void Info(string source, string message);
        void Warn(string source, string message);
        void Error(string source, string message, Exception ex = null);
    }

    /// <summary>
    /// Потокобезопасный файловый логгер с форматом записей, совместимым с log4net PatternLayout.
    /// </summary>
    public class FileLogger : IAppLogger
    {
        private readonly string _logFilePath;
        private readonly LogLevel _minLevel;
        private readonly object _syncLock = new object();

        public FileLogger(string logFilePath, LogLevel minLevel = LogLevel.INFO)
        {
            _logFilePath = logFilePath;
            _minLevel = minLevel;
            var dir = Path.GetDirectoryName(logFilePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
        }

        public void Log(LogLevel level, string source, string message)
        {
            if (level < _minLevel) return;
            string line = string.Format(
                "{0:yyyy-MM-dd HH:mm:ss.fff} [{1}] {2,-5} {3} - {4}",
                DateTime.Now,
                System.Threading.Thread.CurrentThread.ManagedThreadId,
                level,
                source,
                message);
            lock (_syncLock)
            {
                File.AppendAllText(_logFilePath, line + Environment.NewLine, Encoding.UTF8);
            }
        }

        public void Debug(string source, string message) => Log(LogLevel.DEBUG, source, message);
        public void Info(string source, string message) => Log(LogLevel.INFO, source, message);
        public void Warn(string source, string message) => Log(LogLevel.WARN, source, message);

        public void Error(string source, string message, Exception ex = null)
        {
            string full = ex == null ? message : $"{message} | {ex.GetType().Name}: {ex.Message}";
            Log(LogLevel.ERROR, source, full);
        }
    }
}
