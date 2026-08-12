using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace TryAR.Logging
{
    /// <summary>
    /// ファイルにDebug.Logを記録するシステム
    /// 実機テスト後にログファイルを確認できます
    /// ログファイルは Application.persistentDataPath に保存されます
    /// Quest: /sdcard/Android/data/[packagename]/files/
    /// </summary>
    public class FileLogger : MonoBehaviour
    {
        private static FileLogger _instance;
        public static FileLogger Instance => _instance;

        [Header("Settings")]
        [SerializeField] private bool _enableFileLogging = true;
        [SerializeField] private bool _logOnlyErrors = false;
        [SerializeField] private string _logFileName = "debug_log.txt";
        [SerializeField] private int _maxLogFileSizeKB = 1024; // 1MB max

        [Header("Filter (optional)")]
        [SerializeField] private string _filterPrefix = ""; // 例: "[ArUco" で ArUco関連のみ記録

        private string _logFilePath;
        private StringBuilder _logBuffer;
        private int _bufferFlushCount = 10; // 10行ごとにファイルに書き込み
        private int _currentBufferCount = 0;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);

            InitializeLogger();
        }

        private void InitializeLogger()
        {
            _logFilePath = Path.Combine(Application.persistentDataPath, _logFileName);
            _logBuffer = new StringBuilder();

            // 新しいセッション開始時にヘッダーを追加
            string header = $"\n\n========== NEW SESSION ==========\n" +
                           $"Date: {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n" +
                           $"Device: {SystemInfo.deviceModel}\n" +
                           $"OS: {SystemInfo.operatingSystem}\n" +
                           $"Log Path: {_logFilePath}\n" +
                           $"==================================\n\n";
            
            try
            {
                // ファイルサイズチェック
                if (File.Exists(_logFilePath))
                {
                    var fileInfo = new FileInfo(_logFilePath);
                    if (fileInfo.Length > _maxLogFileSizeKB * 1024)
                    {
                        // ファイルが大きすぎる場合、古いログを削除
                        File.Delete(_logFilePath);
                    }
                }
                
                File.AppendAllText(_logFilePath, header);
                UnityEngine.Debug.Log($"[FileLogger] Initialized. Log file: {_logFilePath}");
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogError($"[FileLogger] Failed to initialize: {e.Message}");
            }
        }

        private void OnEnable()
        {
            Application.logMessageReceived += HandleLog;
        }

        private void OnDisable()
        {
            Application.logMessageReceived -= HandleLog;
            FlushBuffer(); // 残りのログを書き込み
        }

        private void OnApplicationPause(bool pause)
        {
            if (pause)
            {
                FlushBuffer(); // アプリがバックグラウンドに行く時にフラッシュ
            }
        }

        private void OnApplicationQuit()
        {
            FlushBuffer();
        }

        private void HandleLog(string logString, string stackTrace, LogType type)
        {
            if (!_enableFileLogging) return;

            // エラーのみモードの場合
            if (_logOnlyErrors && type != LogType.Error && type != LogType.Exception)
                return;

            // フィルタが設定されている場合
            if (!string.IsNullOrEmpty(_filterPrefix) && !logString.StartsWith(_filterPrefix))
                return;

            string timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
            string logTypeStr = GetLogTypeString(type);
            string logEntry = $"[{timestamp}] [{logTypeStr}] {logString}\n";

            // スタックトレースを追加（エラー/例外の場合のみ）
            if ((type == LogType.Error || type == LogType.Exception) && !string.IsNullOrEmpty(stackTrace))
            {
                logEntry += $"  StackTrace: {stackTrace}\n";
            }

            _logBuffer.Append(logEntry);
            _currentBufferCount++;

            // バッファが一定量溜まったらファイルに書き込み
            if (_currentBufferCount >= _bufferFlushCount)
            {
                FlushBuffer();
            }
        }

        private string GetLogTypeString(LogType type)
        {
            switch (type)
            {
                case LogType.Error: return "ERROR";
                case LogType.Warning: return "WARN";
                case LogType.Exception: return "EXCEPTION";
                case LogType.Assert: return "ASSERT";
                default: return "INFO";
            }
        }

        private void FlushBuffer()
        {
            if (_logBuffer.Length == 0) return;

            try
            {
                File.AppendAllText(_logFilePath, _logBuffer.ToString());
                _logBuffer.Clear();
                _currentBufferCount = 0;
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogError($"[FileLogger] Failed to write log: {e.Message}");
            }
        }

        /// <summary>
        /// ログファイルのパスを取得
        /// </summary>
        public string GetLogFilePath() => _logFilePath;

        /// <summary>
        /// ログをすぐにファイルに書き込み
        /// </summary>
        public void ForceFlush() => FlushBuffer();

        /// <summary>
        /// ログファイルをクリア
        /// </summary>
        public void ClearLogFile()
        {
            try
            {
                if (File.Exists(_logFilePath))
                {
                    File.Delete(_logFilePath);
                    UnityEngine.Debug.Log("[FileLogger] Log file cleared.");
                }
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogError($"[FileLogger] Failed to clear log: {e.Message}");
            }
        }

        /// <summary>
        /// カスタムログを直接記録
        /// </summary>
        public void Log(string message)
        {
            if (!_enableFileLogging) return;
            
            string timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
            string logEntry = $"[{timestamp}] [CUSTOM] {message}\n";
            _logBuffer.Append(logEntry);
            _currentBufferCount++;
            
            if (_currentBufferCount >= _bufferFlushCount)
            {
                FlushBuffer();
            }
        }
    }
}
