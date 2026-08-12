using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using TryAR.Snap;

namespace TryAR.ExerciseManage
{
    /// <summary>
    /// 学習者の演習記録を管理し、JSONファイルとして保存するロガー
    /// </summary>
    public class ExerciseLogger : MonoBehaviour
    {
        #region Singleton
        public static ExerciseLogger Instance { get; private set; }
        #endregion

        #region Serializable Data Classes
        [Serializable]
        public class ExerciseEvent
        {
            public string participantId;
            public string scenarioId;
            public string eventTime;
            public string eventType;
            public float elapsedTime;
            public string completionStatus;
            public string connectionResult;
            public string errorType;
            public string relatedConceptId;
        }

        [Serializable]
        public class ConnectionEvent
        {
            public string timestamp;
            public string eventTime;
            public string eventType; // "CONNECT" or "DISCONNECT"
            public float elapsedTime;
            public string deviceA;
            public string portA;
            public string deviceB;
            public string portB;
            public string fromDevice;
            public string fromPort;
            public string toDevice;
            public string toPort;
            public string cableType;
            public string connectionResult;
            public string errorType;
            public string relatedConceptId;
        }

        [Serializable]
        public class MarkerEvent
        {
            public string timestamp;
            public string eventTime;
            public string eventType; // "DETECTED" or "LOST"
            public float elapsedTime;
            public int markerId;
        }

        [Serializable]
        public class HintRecord
        {
            public string timestamp;
            public string eventTime;
            public float elapsedTime;
            public string displayedAt;
            public int hintRequestCount;
            public string aiConnectionState;
            public string currentPlantUml;
            public string answerPlantUml;
            public string diagramText;
            public string hintText;
            public string prompt;
            public string response;
            public float responseTimeSeconds; // ヒント要求から表示までの時間
        }

        [Serializable]
        public class DiagramGenerationRecord
        {
            public string timestamp;
            public string eventTime;
            public float elapsedTime;
            public float codeGenerationTimeSeconds;  // PlantUMLコード生成時間
            public float imageRenderingTimeSeconds;  // 画像レンダリング時間
            public float totalTimeSeconds;           // 合計時間
        }

        [Serializable]
        public class FeedbackRecord
        {
            public string timestamp;
            public string eventTime;
            public float elapsedTime;
            public string displayedAt;
            public int hintRequestCount;
            public string aiConnectionState;
            public string currentPlantUml;
            public string answerPlantUml;
            public string diagramText;
            public string feedbackText;
            public string prompt;
            public string response;
        }

        [Serializable]
        public class ExerciseSession
        {
            // 1. セッション情報
            public string sessionId;
            public string participantId;
            public string sceneName;  // 使用したシーン名
            public string experimentCondition;
            public string scenarioId;
            public string scenarioName;
            public string startTime;
            public string endTime;
            public float totalDurationSeconds;
            public string completionStatus;

            // 2. 演習パフォーマンス
            public bool isCompleted;
            public int totalCheckAttempts;
            public int errorCount;
            public int correctConnectionCount;
            public int totalRequiredConnections;

            // 3. AIヒント使用履歴
            public int hintRequestCount;
            public List<string> hintRequestTimestamps = new List<string>();
            public List<HintRecord> hintRecords = new List<HintRecord>();

            // 4. 接続操作履歴
            public List<ExerciseEvent> eventRecords = new List<ExerciseEvent>();
            public List<ConnectionEvent> connectionEvents = new List<ConnectionEvent>();
            public string finalConnectionState;

            // 5. 時間的指標
            public float timeToFirstCheck;
            public float timeToCompletion;
            public List<float> timeBetweenChecks = new List<float>();
            public List<float> timeBetweenHints = new List<float>();

            // 6. 学習行動パターン
            public int checkAttemptsBeforeHint;
            public int checkAttemptsAfterHint;
            public int selfCorrectionCount;

            // 7. マーカー追跡データ
            public List<MarkerEvent> markerEvents = new List<MarkerEvent>();
            public float averageMarkerVisibilityRate;

            // 8. デバイス・環境情報
            public string deviceModel;
            public string appVersion;
            public string unityVersion;

            // 9. フィードバック記録
            public FeedbackRecord feedbackRecord;

            // 10. 追加分析データ
            public int incorrectConnectionAttempts;
            public int connectionRetryCount;
            public float averageTimeBetweenConnections;

            // 13. 高校生検証用追加フィールド
            public int wrongConnectionCount;
            public int resetCount;

            // 11. AI応答時間計測
            public List<float> hintResponseTimes = new List<float>();
            public float averageHintResponseTime;

            // 12. PlantUML図生成時間計測
            public List<DiagramGenerationRecord> diagramGenerationRecords = new List<DiagramGenerationRecord>();
        }
        #endregion

        #region Settings
        [Header("Settings")]
        [SerializeField] private string _logFolderName = "ExerciseLogs";
        [SerializeField] private string _appVersion = "1.0.0";
        [SerializeField] private bool _aiEnabled = true;
        #endregion

        #region Constants
        private const string CompletionStatusInProgress = "in_progress";
        private const string CompletionStatusCompleted = "completed";
        private const string CompletionStatusInterrupted = "interrupted";
        private const string CompletionStatusFailed = "failed";
        private const string EventTypeSessionStart = "SESSION_START";
        private const string EventTypeSessionEnd = "SESSION_END";
        private const string EventTypeCheck = "CHECK";
        private const string EventTypeHintRequest = "HINT_REQUEST";
        private const string EventTypeHintResponse = "HINT_RESPONSE";
        private const string EventTypeFeedbackShown = "FEEDBACK_SHOWN";
        private const string EventTypeReset = "RESET";
        private const string EventTypePartialConnect = "PARTIAL_CONNECT";
        private const string EventTypePartialDisconnect = "PARTIAL_DISCONNECT";
        private const string AnalysisCsvHeader = "participantId,scenarioId,eventTime,eventType,elapsedTime,completionStatus,connectionResult,errorType,relatedConceptId";
        #endregion

        #region Private Fields
        private ExerciseSession _currentSession;
        private DateTime _sessionStartTime;
        private DateTime _lastCheckTime;
        private DateTime _lastHintTime;
        private int _participantCounter = 0;
        private string _nextParticipantIdOverride = "";
        private bool _isSessionActive = false;
        private bool _hasUsedHint = false;
        private int _checksBeforeFirstHint = 0;

        // マーカー追跡用
        private Dictionary<int, bool> _markerVisibility = new Dictionary<int, bool>();
        private float _totalMarkerVisibleTime = 0f;
        private float _totalMarkerTrackingTime = 0f;
        #endregion

        #region Public Properties
        public bool IsSessionActive => _isSessionActive;
        public ExerciseSession CurrentSession => _currentSession;
        
        /// <summary>
        /// 次のセッションで使用される被験者ID（プレビュー用）
        /// </summary>
        public string NextParticipantId => string.IsNullOrEmpty(_nextParticipantIdOverride)
            ? $"P{(_participantCounter + 1):D3}"
            : _nextParticipantIdOverride;
        
        /// <summary>
        /// 現在の被験者カウンター番号
        /// </summary>
        public int CurrentParticipantNumber => _participantCounter + 1;

        /// <summary>
        /// ログ保存先ディレクトリのパス
        /// </summary>
        public string LogDirectory => Path.Combine(Application.persistentDataPath, _logFolderName);
        #endregion

        #region Public Session Control

        /// <summary>
        /// セッションを終了せずに現在のログを中間保存する。
        /// 実験者パネルの「ログ保存」ボタン用。
        /// </summary>
        public void SaveCurrentSessionSnapshot()
        {
            if (_currentSession == null)
            {
                Debug.LogWarning("[ExerciseLogger] 保存するセッションがありません。");
                return;
            }

            SaveToFile();
            Debug.Log("[ExerciseLogger] Session snapshot saved (session still active).");
        }

        /// <summary>
        /// 実験条件を設定する（AI_ENABLED / AI_DISABLED）。
        /// セッション開始前に呼び出すと次のセッションに反映される。
        /// セッション中に呼び出すと現在のセッションも更新される。
        /// </summary>
        public void SetExperimentCondition(bool aiEnabled)
        {
            _aiEnabled = aiEnabled;

            if (_isSessionActive && _currentSession != null)
            {
                _currentSession.experimentCondition = aiEnabled ? "AI_ENABLED" : "AI_DISABLED";
                Debug.Log($"[ExerciseLogger] Experiment condition updated: {_currentSession.experimentCondition}");
            }
        }

        /// <summary>
        /// 次に開始するセッションの参加者IDを明示指定する。
        /// 空欄を渡すと自動採番に戻る。
        /// </summary>
        public bool SetNextParticipantId(string participantId)
        {
            if (_isSessionActive)
            {
                Debug.LogWarning("[ExerciseLogger] セッション中は次の参加者IDを変更できません。");
                return false;
            }

            string normalized = NormalizeParticipantId(participantId);
            _nextParticipantIdOverride = normalized;

            Debug.Log(string.IsNullOrEmpty(normalized)
                ? "[ExerciseLogger] Next participant ID reset to auto numbering."
                : $"[ExerciseLogger] Next participant ID set: {normalized}");

            return true;
        }

        /// <summary>
        /// 現在のセッションがあればその参加者IDを更新し、なければ次回セッションIDを指定する。
        /// 実験者パネルで本番前にIDを合わせるためのAPI。
        /// </summary>
        public bool SetParticipantId(string participantId)
        {
            string normalized = NormalizeParticipantId(participantId);
            if (string.IsNullOrEmpty(normalized))
            {
                return SetNextParticipantId("");
            }

            if (_isSessionActive && _currentSession != null)
            {
                _currentSession.participantId = normalized;

                if (_currentSession.eventRecords != null)
                {
                    foreach (var record in _currentSession.eventRecords)
                    {
                        record.participantId = normalized;
                    }
                }

                UpdateCounterFromParticipantId(normalized);
                SaveParticipantCounter();
                Debug.Log($"[ExerciseLogger] Current participant ID updated: {normalized}");
                return true;
            }

            return SetNextParticipantId(normalized);
        }

        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                LoadParticipantCounter();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void OnApplicationQuit()
        {
            if (_isSessionActive)
            {
                EndSession(false);
            }
        }
        #endregion

        #region Session Management
        /// <summary>
        /// 新しい演習セッションを開始
        /// </summary>
        public void StartSession()
        {
            StartSession(null);
        }

        public void StartSession(ScenarioData scenario)
        {
            if (_isSessionActive)
            {
                Debug.LogWarning("[ExerciseLogger] セッションは既に開始されています。");
                return;
            }

            _sessionStartTime = DateTime.Now;
            _lastCheckTime = _sessionStartTime;
            _lastHintTime = _sessionStartTime;
            _hasUsedHint = false;
            _checksBeforeFirstHint = 0;
            ScenarioData sessionScenario = ResolveSessionScenario(scenario);

            _currentSession = new ExerciseSession
            {
                sessionId = GenerateSessionId(),
                participantId = GenerateParticipantId(),
                experimentCondition = _aiEnabled ? "AI_ENABLED" : "AI_DISABLED",
                scenarioId = GetScenarioId(sessionScenario),
                scenarioName = sessionScenario != null ? sessionScenario.ScenarioName : "",
                startTime = _sessionStartTime.ToString("yyyy-MM-dd HH:mm:ss"),
                sceneName = SceneManager.GetActiveScene().name,  // 現在のシーン名を記録
                completionStatus = CompletionStatusInProgress,
                deviceModel = SystemInfo.deviceModel,
                appVersion = _appVersion,
                unityVersion = Application.unityVersion
            };

            _isSessionActive = true;
            AddExerciseEvent(_sessionStartTime, EventTypeSessionStart);
            Debug.Log($"[ExerciseLogger] Session started: {_currentSession.sessionId} (Participant: {_currentSession.participantId})");
        }

        /// <summary>
        /// 演習セッションを終了し、ファイルに保存
        /// </summary>
        public void EndSession(bool completed)
        {
            if (!_isSessionActive)
            {
                Debug.LogWarning("[ExerciseLogger] アクティブなセッションがありません。");
                return;
            }

            DateTime endTime = DateTime.Now;
            bool finalCompleted = completed || _currentSession.isCompleted;
            ApplySessionEndState(finalCompleted, endTime);

            // 学習行動パターンの計算
            _currentSession.checkAttemptsBeforeHint = _checksBeforeFirstHint;
            _currentSession.checkAttemptsAfterHint = _currentSession.totalCheckAttempts - _checksBeforeFirstHint;

            // マーカー可視率の計算
            if (_totalMarkerTrackingTime > 0)
            {
                _currentSession.averageMarkerVisibilityRate = (_totalMarkerVisibleTime / _totalMarkerTrackingTime) * 100f;
            }

            AddExerciseEvent(endTime, EventTypeSessionEnd);
            UpdateEventCompletionStatus(_currentSession.completionStatus);

            // ファイルに保存
            SaveToFile();

            _isSessionActive = false;
            Debug.Log($"[ExerciseLogger] Session ended: {_currentSession.sessionId} (Completed: {finalCompleted})");
        }

        public void MarkSessionCompletedForFeedback()
        {
            if (!_isSessionActive)
            {
                return;
            }

            ApplySessionEndState(true, DateTime.Now);
            UpdateEventCompletionStatus(_currentSession.completionStatus);
        }

        public void EnsureSessionExists()
        {
            if (_currentSession == null)
            {
                StartSession();
            }
        }

        private void ApplySessionEndState(bool completed, DateTime endTime)
        {
            _currentSession.endTime = endTime.ToString("yyyy-MM-dd HH:mm:ss");
            _currentSession.totalDurationSeconds = (float)(endTime - _sessionStartTime).TotalSeconds;
            _currentSession.isCompleted = completed;
            _currentSession.completionStatus = completed ? CompletionStatusCompleted : CompletionStatusInterrupted;
            _currentSession.checkAttemptsBeforeHint = _checksBeforeFirstHint;
            _currentSession.checkAttemptsAfterHint = _currentSession.totalCheckAttempts - _checksBeforeFirstHint;

            if (_totalMarkerTrackingTime > 0)
            {
                _currentSession.averageMarkerVisibilityRate = (_totalMarkerVisibleTime / _totalMarkerTrackingTime) * 100f;
            }
        }
        #endregion

        #region Event Logging
        /// <summary>
        /// 判定ボタン押下をログ
        /// </summary>
        public void LogCheckAttempt(
            bool isCorrect,
            int correctCount,
            int totalRequired,
            string errorType = "",
            string relatedConceptId = "")
        {
            if (!_isSessionActive) return;

            DateTime now = DateTime.Now;
            _currentSession.totalCheckAttempts++;

            if (!isCorrect)
            {
                _currentSession.errorCount++;
            }

            // 時間計測
            if (_currentSession.totalCheckAttempts == 1)
            {
                _currentSession.timeToFirstCheck = (float)(now - _sessionStartTime).TotalSeconds;
            }
            else
            {
                float interval = (float)(now - _lastCheckTime).TotalSeconds;
                _currentSession.timeBetweenChecks.Add(interval);
            }
            _lastCheckTime = now;

            // ヒント使用前のカウント
            if (!_hasUsedHint)
            {
                _checksBeforeFirstHint = _currentSession.totalCheckAttempts;
            }

            _currentSession.correctConnectionCount = correctCount;
            _currentSession.totalRequiredConnections = totalRequired;

            // 正解時の時間記録
            if (isCorrect)
            {
                _currentSession.timeToCompletion = (float)(now - _sessionStartTime).TotalSeconds;
            }

            AddExerciseEvent(
                now,
                EventTypeCheck,
                isCorrect ? "correct" : "incorrect",
                isCorrect ? "" : errorType,
                isCorrect ? "" : relatedConceptId);

            Debug.Log($"[ExerciseLogger] Check logged: Correct={isCorrect}, Attempts={_currentSession.totalCheckAttempts}");
        }

        /// <summary>
        /// AIヒント要求をログ
        /// </summary>
        public void LogHintRequest(
            string prompt = "",
            List<NetworkExerciseManager.CurrentConnection> currentConnections = null,
            string currentPlantUml = "",
            string answerPlantUml = "")
        {
            if (!_isSessionActive) return;

            DateTime now = DateTime.Now;
            string eventTime = FormatEventTime(now);
            _currentSession.hintRequestCount++;
            _currentSession.hintRequestTimestamps.Add(eventTime);

            // 時間計測
            if (_currentSession.hintRequestCount > 1)
            {
                float interval = (float)(now - _lastHintTime).TotalSeconds;
                _currentSession.timeBetweenHints.Add(interval);
            }
            _lastHintTime = now;

            // 自己修正カウント（ヒント使用前に判定を試みていた場合）
            if (!_hasUsedHint && _currentSession.totalCheckAttempts > 0)
            {
                _currentSession.selfCorrectionCount = _currentSession.totalCheckAttempts;
            }
            _hasUsedHint = true;

            // ヒント記録を追加（レスポンスは後で追加）
            _currentSession.hintRecords.Add(new HintRecord
            {
                timestamp = eventTime,
                eventTime = eventTime,
                elapsedTime = GetElapsedTime(now),
                displayedAt = "",
                hintRequestCount = _currentSession.hintRequestCount,
                aiConnectionState = RedactPotentialSecrets(BuildConnectionStateText(currentConnections)),
                currentPlantUml = RedactPotentialSecrets(currentPlantUml),
                answerPlantUml = RedactPotentialSecrets(answerPlantUml),
                diagramText = RedactPotentialSecrets(currentPlantUml),
                hintText = "",
                prompt = RedactPotentialSecrets(prompt),
                response = "" // レスポンス受信時に更新
            });

            AddExerciseEvent(now, EventTypeHintRequest);

            Debug.Log($"[ExerciseLogger] Hint request logged: Count={_currentSession.hintRequestCount}");
        }

        /// <summary>
        /// AIヒントレスポンスを記録
        /// </summary>
        public void LogHintResponse(string response, float responseTimeSeconds = 0f)
        {
            if (!_isSessionActive) return;

            DateTime now = DateTime.Now;

            if (_currentSession.hintRecords.Count > 0)
            {
                var lastRecord = _currentSession.hintRecords[_currentSession.hintRecords.Count - 1];
                string safeResponse = RedactPotentialSecrets(response);
                lastRecord.response = safeResponse;
                lastRecord.hintText = safeResponse;
                lastRecord.displayedAt = FormatEventTime(now);
                lastRecord.responseTimeSeconds = responseTimeSeconds;

                // 応答時間をリストに追加
                _currentSession.hintResponseTimes.Add(responseTimeSeconds);

                // 平均応答時間を計算
                float totalTime = 0f;
                foreach (var time in _currentSession.hintResponseTimes)
                {
                    totalTime += time;
                }
                _currentSession.averageHintResponseTime = totalTime / _currentSession.hintResponseTimes.Count;
            }

            AddExerciseEvent(now, EventTypeHintResponse);

            Debug.Log($"[ExerciseLogger] Hint response logged (Response time: {responseTimeSeconds:F2}s)");
        }

        /// <summary>
        /// PlantUML図生成時間を記録
        /// </summary>
        public void LogDiagramGeneration(float codeGenerationTime, float imageRenderingTime)
        {
            if (!_isSessionActive) return;

            DateTime now = DateTime.Now;
            string eventTime = FormatEventTime(now);

            var record = new DiagramGenerationRecord
            {
                timestamp = eventTime,
                eventTime = eventTime,
                elapsedTime = GetElapsedTime(now),
                codeGenerationTimeSeconds = codeGenerationTime,
                imageRenderingTimeSeconds = imageRenderingTime,
                totalTimeSeconds = codeGenerationTime + imageRenderingTime
            };

            _currentSession.diagramGenerationRecords.Add(record);

            Debug.Log($"[ExerciseLogger] Diagram generation logged (Code: {codeGenerationTime:F2}s, Image: {imageRenderingTime:F2}s, Total: {record.totalTimeSeconds:F2}s)");
        }

        /// <summary>
        /// 接続イベントをログ
        /// </summary>
        public void LogConnectionEvent(string eventType, string deviceA, string portA, 
                                        string deviceB, string portB, string cableType)
        {
            LogConnectionEvent(eventType, deviceA, portA, deviceB, portB, cableType, "", "", "");
        }

        /// <summary>
        /// 接続イベントを正誤結果つきでログ
        /// </summary>
        public void LogConnectionEvent(string eventType, string deviceA, string portA,
                                        string deviceB, string portB, string cableType,
                                        string connectionResult)
        {
            LogConnectionEvent(eventType, deviceA, portA, deviceB, portB, cableType, connectionResult, "", "");
        }

        public void LogConnectionEvent(string eventType, string deviceA, string portA,
                                        string deviceB, string portB, string cableType,
                                        string connectionResult, string errorType,
                                        string relatedConceptId)
        {
            if (!_isSessionActive) return;

            DateTime now = DateTime.Now;
            string eventTimeText = FormatEventTime(now);

            _currentSession.connectionEvents.Add(new ConnectionEvent
            {
                timestamp = eventTimeText,
                eventTime = eventTimeText,
                eventType = eventType,
                elapsedTime = GetElapsedTime(now),
                deviceA = deviceA,
                portA = portA,
                deviceB = deviceB,
                portB = portB,
                fromDevice = deviceA,
                fromPort = portA,
                toDevice = deviceB,
                toPort = portB,
                cableType = cableType,
                connectionResult = connectionResult,
                errorType = errorType,
                relatedConceptId = relatedConceptId
            });

            AddExerciseEvent(now, eventType, connectionResult, errorType, relatedConceptId);

            Debug.Log($"[ExerciseLogger] Connection {eventType}: {deviceA}:{portA} <-> {deviceB}:{portB} ({connectionResult})");
        }

        /// <summary>
        /// マーカーイベントをログ
        /// </summary>
        public void LogMarkerEvent(string eventType, int markerId)
        {
            if (!_isSessionActive) return;

            DateTime now = DateTime.Now;
            string eventTimeText = FormatEventTime(now);

            _currentSession.markerEvents.Add(new MarkerEvent
            {
                timestamp = eventTimeText,
                eventTime = eventTimeText,
                eventType = eventType,
                elapsedTime = GetElapsedTime(now),
                markerId = markerId
            });

            // 可視率計算用
            _markerVisibility[markerId] = (eventType == "DETECTED");
        }

        /// <summary>
        /// 最終接続状態を設定
        /// </summary>
        public void SetFinalConnectionState(string plantUmlCode)
        {
            if (!_isSessionActive) return;
            _currentSession.finalConnectionState = plantUmlCode;
        }

        /// <summary>
        /// AIフィードバックを記録
        /// </summary>
        public void LogFeedback(
            string prompt,
            string response,
            List<NetworkExerciseManager.CurrentConnection> currentConnections = null,
            string currentPlantUml = "",
            string answerPlantUml = "")
        {
            if (!_isSessionActive) return;

            DateTime now = DateTime.Now;
            string eventTime = FormatEventTime(now);

            _currentSession.feedbackRecord = new FeedbackRecord
            {
                timestamp = eventTime,
                eventTime = eventTime,
                elapsedTime = GetElapsedTime(now),
                displayedAt = eventTime,
                hintRequestCount = _currentSession.hintRequestCount,
                aiConnectionState = RedactPotentialSecrets(BuildConnectionStateText(currentConnections)),
                currentPlantUml = RedactPotentialSecrets(currentPlantUml),
                answerPlantUml = RedactPotentialSecrets(answerPlantUml),
                diagramText = RedactPotentialSecrets(currentPlantUml),
                feedbackText = RedactPotentialSecrets(response),
                prompt = RedactPotentialSecrets(prompt),
                response = RedactPotentialSecrets(response)
            };

            // 接続分析データを計算
            CalculateConnectionMetrics();
            AddExerciseEvent(now, EventTypeFeedbackShown);

            Debug.Log($"[ExerciseLogger] Feedback logged");
        }

        /// <summary>
        /// 演習リセットをログ
        /// </summary>
        public void LogReset()
        {
            if (!_isSessionActive) return;

            DateTime now = DateTime.Now;
            _currentSession.resetCount++;
            AddExerciseEvent(now, EventTypeReset);

            Debug.Log($"[ExerciseLogger] Reset logged: Count={_currentSession.resetCount}");
        }

        /// <summary>
        /// 片側だけの接続イベントをログ
        /// </summary>
        public void LogPartialConnectionEvent(string eventType, string deviceA, string portA, string cableType)
        {
            if (!_isSessionActive) return;

            DateTime now = DateTime.Now;
            string eventTimeText = FormatEventTime(now);

            _currentSession.connectionEvents.Add(new ConnectionEvent
            {
                timestamp = eventTimeText,
                eventTime = eventTimeText,
                eventType = eventType,
                elapsedTime = GetElapsedTime(now),
                deviceA = deviceA,
                portA = portA,
                deviceB = "",
                portB = "",
                fromDevice = deviceA,
                fromPort = portA,
                toDevice = "",
                toPort = "",
                cableType = cableType,
                connectionResult = "",
                errorType = "",
                relatedConceptId = ""
            });

            AddExerciseEvent(now, eventType);

            Debug.Log($"[ExerciseLogger] Partial {eventType}: {deviceA}:{portA} ({cableType})");
        }

        /// <summary>
        /// 間違った接続をログ
        /// </summary>
        public void LogIncorrectConnection(string deviceA, string portA, string deviceB, string portB)
        {
            if (!_isSessionActive) return;
            _currentSession.incorrectConnectionAttempts++;
            Debug.Log($"[ExerciseLogger] Incorrect connection: {deviceA}:{portA} <-> {deviceB}:{portB}");
        }

        /// <summary>
        /// 接続メトリクスを計算
        /// </summary>
        private void CalculateConnectionMetrics()
        {
            if (_currentSession.connectionEvents.Count < 2) return;

            // 接続間の平均時間を計算
            float totalInterval = 0;
            int intervalCount = 0;
            DateTime? lastTime = null;
            Dictionary<string, int> connectionCounts = new Dictionary<string, int>();

            foreach (var evt in _currentSession.connectionEvents)
            {
                if (DateTime.TryParse(evt.timestamp, out DateTime eventTime))
                {
                    if (lastTime.HasValue)
                    {
                        totalInterval += (float)(eventTime - lastTime.Value).TotalSeconds;
                        intervalCount++;
                    }
                    lastTime = eventTime;
                }

                // 再試行カウント
                string connectionKey = $"{evt.deviceA}:{evt.portA}-{evt.deviceB}:{evt.portB}";
                if (!connectionCounts.ContainsKey(connectionKey))
                {
                    connectionCounts[connectionKey] = 0;
                }
                connectionCounts[connectionKey]++;
            }

            if (intervalCount > 0)
            {
                _currentSession.averageTimeBetweenConnections = totalInterval / intervalCount;
            }

            // 再試行回数をカウント
            foreach (var count in connectionCounts.Values)
            {
                if (count > 1)
                {
                    _currentSession.connectionRetryCount += (count - 1);
                }
            }
        }
        #endregion

        #region Event Helpers
        private ScenarioData ResolveSessionScenario(ScenarioData scenario)
        {
            if (scenario != null)
            {
                return scenario;
            }

            GameSceneManager manager = GameSceneManager.Instance;
            return manager != null ? manager.CurrentScenario : null;
        }

        private string GetScenarioId(ScenarioData scenario)
        {
            if (scenario != null)
            {
                return scenario.ScenarioId.ToString(CultureInfo.InvariantCulture);
            }

            GameSceneManager manager = GameSceneManager.Instance;
            if (manager != null && manager.CurrentScenarioId >= 0)
            {
                return manager.CurrentScenarioId.ToString(CultureInfo.InvariantCulture);
            }

            return "";
        }

        private void AddExerciseEvent(
            DateTime eventTime,
            string eventType,
            string connectionResult = "",
            string errorType = "",
            string relatedConceptId = "")
        {
            if (_currentSession == null)
            {
                return;
            }

            _currentSession.eventRecords.Add(new ExerciseEvent
            {
                participantId = _currentSession.participantId,
                scenarioId = _currentSession.scenarioId,
                eventTime = FormatEventTime(eventTime),
                eventType = eventType ?? "",
                elapsedTime = GetElapsedTime(eventTime),
                completionStatus = string.IsNullOrEmpty(_currentSession.completionStatus)
                    ? CompletionStatusInProgress
                    : _currentSession.completionStatus,
                connectionResult = connectionResult ?? "",
                errorType = errorType ?? "",
                relatedConceptId = relatedConceptId ?? ""
            });
        }

        private void UpdateEventCompletionStatus(string completionStatus)
        {
            if (_currentSession == null || _currentSession.eventRecords == null)
            {
                return;
            }

            foreach (var record in _currentSession.eventRecords)
            {
                record.completionStatus = completionStatus;
            }
        }

        private static string FormatEventTime(DateTime eventTime)
        {
            return eventTime.ToString("yyyy-MM-dd HH:mm:ss");
        }

        private float GetElapsedTime(DateTime eventTime)
        {
            return Math.Max(0f, (float)(eventTime - _sessionStartTime).TotalSeconds);
        }

        private static string BuildConnectionStateText(List<NetworkExerciseManager.CurrentConnection> connections)
        {
            if (connections == null || connections.Count == 0)
            {
                return "接続なし";
            }

            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < connections.Count; i++)
            {
                NetworkExerciseManager.CurrentConnection connection = connections[i];
                builder.Append(i + 1);
                builder.Append(". ");
                builder.Append(FormatPort(connection?.portA));
                builder.Append(" <-> ");
                builder.Append(FormatPort(connection?.portB));
                builder.Append(" / ");
                builder.Append(connection != null ? connection.cableType.ToString() : "");
                builder.AppendLine();
            }

            return builder.ToString().TrimEnd();
        }

        private static string FormatPort(NetworkPortIdentity port)
        {
            if (port == null)
            {
                return "Unknown";
            }

            return $"{port.deviceType}:{port.portType}";
        }

        private static string RedactPotentialSecrets(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return "";
            }

            string redacted = Regex.Replace(value, @"sk-[A-Za-z0-9_\-]{12,}", "[REDACTED_API_KEY]");
            redacted = Regex.Replace(redacted, @"(?i)(api[_\- ]?key\s*[:=]\s*)\S+", "$1[REDACTED]");
            redacted = Regex.Replace(redacted, @"(?i)(authorization\s*[:=]\s*bearer\s+)\S+", "$1[REDACTED]");
            return redacted;
        }
        #endregion

        #region File Operations
        /// <summary>
        /// セッションデータをJSONファイルに保存
        /// </summary>
        private void SaveToFile()
        {
            string logDirectory = Path.Combine(Application.persistentDataPath, _logFolderName);

            // ディレクトリが存在しない場合は作成
            if (!Directory.Exists(logDirectory))
            {
                Directory.CreateDirectory(logDirectory);
            }

            string fileBaseName = $"session_{DateTime.Now:yyyyMMdd_HHmmss}_{_currentSession.participantId}";
            string jsonFilePath = Path.Combine(logDirectory, $"{fileBaseName}.json");
            string csvFilePath = Path.Combine(logDirectory, $"{fileBaseName}_events.csv");

            try
            {
                string json = JsonUtility.ToJson(_currentSession, true);
                File.WriteAllText(jsonFilePath, json, Encoding.UTF8);
                SaveEventCsv(csvFilePath);
                Debug.Log($"[ExerciseLogger] Session saved to: {jsonFilePath}");
                Debug.Log($"[ExerciseLogger] Event CSV saved to: {csvFilePath}");
            }
            catch (Exception e)
            {
                _currentSession.completionStatus = CompletionStatusFailed;
                UpdateEventCompletionStatus(CompletionStatusFailed);
                Debug.LogError($"[ExerciseLogger] Failed to save session: {e.Message}");
            }
        }

        private void SaveEventCsv(string csvFilePath)
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine(AnalysisCsvHeader);

            if (_currentSession.eventRecords != null)
            {
                foreach (var record in _currentSession.eventRecords)
                {
                    builder.Append(CsvEscape(record.participantId));
                    builder.Append(',');
                    builder.Append(CsvEscape(record.scenarioId));
                    builder.Append(',');
                    builder.Append(CsvEscape(record.eventTime));
                    builder.Append(',');
                    builder.Append(CsvEscape(record.eventType));
                    builder.Append(',');
                    builder.Append(record.elapsedTime.ToString("0.###", CultureInfo.InvariantCulture));
                    builder.Append(',');
                    builder.Append(CsvEscape(record.completionStatus));
                    builder.Append(',');
                    builder.Append(CsvEscape(record.connectionResult));
                    builder.Append(',');
                    builder.Append(CsvEscape(record.errorType));
                    builder.Append(',');
                    builder.Append(CsvEscape(record.relatedConceptId));
                    builder.AppendLine();
                }
            }

            File.WriteAllText(csvFilePath, builder.ToString(), Encoding.UTF8);
        }

        private static string CsvEscape(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return "";
            }

            if (value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) < 0)
            {
                return value;
            }

            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        /// <summary>
        /// 被験者カウンターを読み込み
        /// </summary>
        private void LoadParticipantCounter()
        {
            string counterPath = Path.Combine(Application.persistentDataPath, _logFolderName, "participant_counter.txt");
            
            if (File.Exists(counterPath))
            {
                try
                {
                    string content = File.ReadAllText(counterPath);
                    int.TryParse(content, out _participantCounter);
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[ExerciseLogger] Failed to load counter: {e.Message}");
                }
            }
        }

        /// <summary>
        /// 被験者カウンターを保存
        /// </summary>
        private void SaveParticipantCounter()
        {
            string logDirectory = Path.Combine(Application.persistentDataPath, _logFolderName);
            
            if (!Directory.Exists(logDirectory))
            {
                Directory.CreateDirectory(logDirectory);
            }

            string counterPath = Path.Combine(logDirectory, "participant_counter.txt");
            
            try
            {
                File.WriteAllText(counterPath, _participantCounter.ToString());
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[ExerciseLogger] Failed to save counter: {e.Message}");
            }
        }
        #endregion

        #region ID Generation
        private string GenerateSessionId()
        {
            return $"{DateTime.Now:yyyyMMddHHmmss}_{Guid.NewGuid().ToString().Substring(0, 8)}";
        }

        private string GenerateParticipantId()
        {
            if (!string.IsNullOrEmpty(_nextParticipantIdOverride))
            {
                string participantId = _nextParticipantIdOverride;
                UpdateCounterFromParticipantId(participantId);
                _nextParticipantIdOverride = "";
                SaveParticipantCounter();
                return participantId;
            }

            _participantCounter++;
            SaveParticipantCounter();
            return $"P{_participantCounter:D3}";
        }

        private static string NormalizeParticipantId(string participantId)
        {
            if (string.IsNullOrWhiteSpace(participantId))
            {
                return "";
            }

            string normalized = Regex.Replace(participantId.Trim(), @"[^A-Za-z0-9_\-]", "");
            if (normalized.Length > 32)
            {
                normalized = normalized.Substring(0, 32);
            }

            return normalized;
        }

        private void UpdateCounterFromParticipantId(string participantId)
        {
            Match match = Regex.Match(participantId ?? "", @"^P(?<number>\d+)$", RegexOptions.IgnoreCase);
            if (!match.Success)
            {
                return;
            }

            if (int.TryParse(match.Groups["number"].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int explicitNumber)
                && explicitNumber > _participantCounter)
            {
                _participantCounter = explicitNumber;
            }
        }
        #endregion

        #region Public API
        /// <summary>
        /// AI機能の有効/無効を設定
        /// </summary>
        public void SetAIEnabled(bool enabled)
        {
            _aiEnabled = enabled;
            if (_isSessionActive)
            {
                _currentSession.experimentCondition = enabled ? "AI_ENABLED" : "AI_DISABLED";
            }
        }

        /// <summary>
        /// ログファイルの保存先パスを取得
        /// </summary>
        public string GetLogDirectory()
        {
            return Path.Combine(Application.persistentDataPath, _logFolderName);
        }
        #endregion
    }
}
