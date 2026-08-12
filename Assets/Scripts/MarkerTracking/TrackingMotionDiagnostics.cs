using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace TryAR.MarkerTracking
{
    public class TrackingMotionDiagnostics : MonoBehaviour
    {
        [Serializable]
        private class TargetEntry
        {
            public string label;
            public Transform target;
            [NonSerialized] public Vector3 lastPosition;
            [NonSerialized] public Quaternion lastRotation;
            [NonSerialized] public bool hasLast;
        }

        [Header("Capture")]
        [SerializeField] private bool _captureOnStart = true;
        [SerializeField, Min(0.02f)] private float _sampleIntervalSeconds = 0.25f;
        [SerializeField, Min(0.001f)] private float _jumpLogThresholdMeters = 0.2f;
        [SerializeField, Min(0.1f)] private float _consoleLogCooldownSeconds = 0.5f;
        [SerializeField] private bool _enableConsoleJumpLogs = false;
        [SerializeField, Min(16)] private int _flushLineThreshold = 512;

        [Header("Auto Resolve")]
        [SerializeField] private bool _autoResolveTargets = true;
        [SerializeField] private List<TargetEntry> _targets = new List<TargetEntry>();

        private readonly List<string> _pendingLines = new List<string>(64);
        private string _csvPath;
        private float _nextSampleTime;
        private float _nextConsoleLogTime;
        private bool _isCapturing;

        private void Awake()
        {
            if (_autoResolveTargets)
            {
                ResolveDefaultTargets();
            }
        }

        private void OnEnable()
        {
            if (_captureOnStart)
            {
                StartCapture();
            }
        }

        private void OnDisable()
        {
            Flush();
        }

        private void OnApplicationPause(bool pause)
        {
            if (pause)
            {
                Flush();
            }
        }

        private void OnApplicationQuit()
        {
            Flush();
        }

        private void LateUpdate()
        {
            if (!_isCapturing || Time.unscaledTime < _nextSampleTime)
            {
                return;
            }

            _nextSampleTime = Time.unscaledTime + _sampleIntervalSeconds;
            SampleTargets();
        }

        [ContextMenu("Start Capture")]
        public void StartCapture()
        {
            if (_targets.Count == 0 && _autoResolveTargets)
            {
                ResolveDefaultTargets();
            }

            Directory.CreateDirectory(GetDiagnosticsDirectory());
            _csvPath = Path.Combine(GetDiagnosticsDirectory(), $"tracking_motion_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
            _pendingLines.Clear();
            _pendingLines.Add("realtime,unscaledTime,frame,label,posX,posY,posZ,rotX,rotY,rotZ,deltaPos,deltaAngle");
            _isCapturing = true;
            Debug.Log($"[TrackingMotionDiagnostics] Capture started: {_csvPath}");
        }

        [ContextMenu("Stop Capture")]
        public void StopCapture()
        {
            _isCapturing = false;
            Flush();
            Debug.Log($"[TrackingMotionDiagnostics] Capture stopped: {_csvPath}");
        }

        public string GetCsvPath()
        {
            return _csvPath;
        }

        private void ResolveDefaultTargets()
        {
            _targets.Clear();
            AddTarget("CameraRig", FindObjectTransform("[BuildingBlock] Camera Rig"));
            AddTarget("TrackingSpace", FindObjectTransform("TrackingSpace"));
            AddTarget("CenterEyeAnchor", FindObjectTransform("CenterEyeAnchor"));
            AddTarget("ActiveCameraAnchor", FindObjectTransform("ActiveCameraAnchor"));
            AddTarget("Laptop", FindObjectTransform("Laptop"));
            AddTarget("ARGameObject_0", FindObjectTransform("ARGameObject_0 (1)"));
            AddTarget("SC", FindObjectTransform("SC"));
            AddTarget("Wi-fiRouter", FindObjectTransform("Wi-fiRouter"));
            AddTarget("ONU", FindObjectTransform("ONU"));
        }

        private static Transform FindObjectTransform(string objectName)
        {
            var objects = Resources.FindObjectsOfTypeAll<GameObject>();
            foreach (var candidate in objects)
            {
                if (candidate != null &&
                    candidate.name == objectName &&
                    candidate.scene.IsValid())
                {
                    return candidate.transform;
                }
            }

            return null;
        }

        private void AddTarget(string label, Transform target)
        {
            if (target == null)
            {
                Debug.LogWarning($"[TrackingMotionDiagnostics] Target not found: {label}");
                return;
            }

            _targets.Add(new TargetEntry
            {
                label = label,
                target = target
            });
        }

        private void SampleTargets()
        {
            string timestamp = DateTime.Now.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture);
            string time = Time.unscaledTime.ToString("F3", CultureInfo.InvariantCulture);

            foreach (var entry in _targets)
            {
                if (entry == null || entry.target == null)
                {
                    continue;
                }

                Vector3 position = entry.target.position;
                Quaternion rotation = entry.target.rotation;
                float deltaPos = entry.hasLast ? Vector3.Distance(position, entry.lastPosition) : 0f;
                float deltaAngle = entry.hasLast ? Quaternion.Angle(rotation, entry.lastRotation) : 0f;

                _pendingLines.Add(string.Join(",",
                    timestamp,
                    time,
                    Time.frameCount.ToString(CultureInfo.InvariantCulture),
                    EscapeCsv(entry.label),
                    position.x.ToString("F5", CultureInfo.InvariantCulture),
                    position.y.ToString("F5", CultureInfo.InvariantCulture),
                    position.z.ToString("F5", CultureInfo.InvariantCulture),
                    rotation.eulerAngles.x.ToString("F3", CultureInfo.InvariantCulture),
                    rotation.eulerAngles.y.ToString("F3", CultureInfo.InvariantCulture),
                    rotation.eulerAngles.z.ToString("F3", CultureInfo.InvariantCulture),
                    deltaPos.ToString("F5", CultureInfo.InvariantCulture),
                    deltaAngle.ToString("F3", CultureInfo.InvariantCulture)));

                if (_enableConsoleJumpLogs && deltaPos >= _jumpLogThresholdMeters && Time.unscaledTime >= _nextConsoleLogTime)
                {
                    _nextConsoleLogTime = Time.unscaledTime + _consoleLogCooldownSeconds;
                    Debug.Log($"[TrackingMotionDiagnostics] Jump {entry.label}: delta={deltaPos:F3}m pos={position}");
                }

                entry.lastPosition = position;
                entry.lastRotation = rotation;
                entry.hasLast = true;
            }

            if (_pendingLines.Count >= _flushLineThreshold)
            {
                Flush();
            }
        }

        private void Flush()
        {
            if (string.IsNullOrEmpty(_csvPath) || _pendingLines.Count == 0)
            {
                return;
            }

            try
            {
                File.AppendAllLines(_csvPath, _pendingLines);
                _pendingLines.Clear();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[TrackingMotionDiagnostics] Failed to write CSV: {ex.Message}");
            }
        }

        private string GetDiagnosticsDirectory()
        {
            return Path.Combine(Application.persistentDataPath, "TrackingDiagnostics");
        }

        private static string EscapeCsv(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            if (value.Contains(",") || value.Contains("\""))
            {
                return $"\"{value.Replace("\"", "\"\"")}\"";
            }

            return value;
        }
    }
}
