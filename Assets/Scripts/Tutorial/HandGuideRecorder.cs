using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace TryAR.Tutorial
{
    public sealed class HandGuideRecorder : MonoBehaviour
    {
        [Header("Guide Metadata")]
        [SerializeField] private string _guideId = "grab_object";
        [SerializeField] private string _referencePointName = "TutorialBox";
        [SerializeField] private int _fps = 30;
        [SerializeField] private string _hand = "right";
        [SerializeField] private string _coordinateType = "local";

        [Header("Tracked Transforms")]
        [SerializeField] private Transform _wrist;
        [SerializeField] private Transform _thumbTip;
        [SerializeField] private Transform _indexTip;
        [SerializeField] private Transform _referencePoint;

        [Header("Recording")]
        [SerializeField] private bool _recordOnStart;
        [SerializeField] private float _maxDurationSeconds = 20f;

        private readonly List<HandGuideFrame> _frames = new List<HandGuideFrame>();
        private Coroutine _recordingCoroutine;
        private bool _isRecording;
        private float _recordingStartTime;

        public bool IsRecording => _isRecording;
        public int FrameCount => _frames.Count;

        private void Start()
        {
            if (_recordOnStart)
            {
                BeginRecording();
            }
        }

        public void Configure(
            string guideId,
            string referencePointName,
            Transform wrist,
            Transform thumbTip,
            Transform indexTip,
            Transform referencePoint,
            int fps,
            string hand,
            string coordinateType)
        {
            _guideId = guideId;
            _referencePointName = referencePointName;
            _wrist = wrist;
            _thumbTip = thumbTip;
            _indexTip = indexTip;
            _referencePoint = referencePoint;
            _fps = Mathf.Max(1, fps);
            _hand = hand;
            _coordinateType = coordinateType;
        }

        public void BeginRecording()
        {
            if (!HasRequiredTransforms())
            {
                Debug.LogWarning("[HandGuideRecorder] Cannot start recording because one or more tracked transforms are missing.");
                return;
            }

            _frames.Clear();
            _isRecording = true;
            _recordingStartTime = Time.time;

            if (Application.isPlaying)
            {
                if (_recordingCoroutine != null)
                {
                    StopCoroutine(_recordingCoroutine);
                }

                _recordingCoroutine = StartCoroutine(RecordAtFixedRate());
            }
        }

        public void StopRecording()
        {
            _isRecording = false;
            if (_recordingCoroutine != null)
            {
                StopCoroutine(_recordingCoroutine);
                _recordingCoroutine = null;
            }
        }

        public string StopAndSave()
        {
            StopRecording();
            string json = BuildJson();
            string folder = Path.Combine(Application.persistentDataPath, "HandGuides");
            Directory.CreateDirectory(folder);

            string safeGuideId = MakeSafeFileName(_guideId);
            string path = Path.Combine(folder, $"{safeGuideId}_{DateTime.Now:yyyyMMdd_HHmmss}.json");
            File.WriteAllText(path, json);
            Debug.Log($"[HandGuideRecorder] Saved hand guide JSON: {path}");
            return path;
        }

        public void StopRecordingAndSave()
        {
            StopAndSave();
        }

        public bool CaptureFrame(float timeSeconds)
        {
            if (!_isRecording || !HasRequiredTransforms())
            {
                return false;
            }

            _frames.Add(new HandGuideFrame
            {
                time = Mathf.Max(0f, timeSeconds),
                wristPosition = HandGuideVectorUtility.FromVector3(GetSavedPosition(_wrist)),
                wristRotation = HandGuideVectorUtility.FromQuaternion(GetSavedRotation(_wrist)),
                thumbTipPosition = HandGuideVectorUtility.FromVector3(GetSavedPosition(_thumbTip)),
                indexTipPosition = HandGuideVectorUtility.FromVector3(GetSavedPosition(_indexTip))
            });

            return true;
        }

        public string BuildJson()
        {
            var data = new HandGuideData
            {
                guideId = _guideId,
                referencePoint = _referencePointName,
                fps = Mathf.Max(1, _fps),
                hand = _hand,
                coordinateType = _coordinateType,
                frames = _frames.ToArray()
            };

            return JsonUtility.ToJson(data, true);
        }

        private IEnumerator RecordAtFixedRate()
        {
            float frameInterval = 1f / Mathf.Max(1, _fps);
            while (_isRecording)
            {
                float elapsed = Time.time - _recordingStartTime;
                CaptureFrame(elapsed);

                if (_maxDurationSeconds > 0f && elapsed >= _maxDurationSeconds)
                {
                    StopRecording();
                    yield break;
                }

                yield return new WaitForSeconds(frameInterval);
            }
        }

        private bool HasRequiredTransforms()
        {
            return _wrist != null && _thumbTip != null && _indexTip != null;
        }

        private Vector3 GetSavedPosition(Transform source)
        {
            if (UsesLocalReference() && _referencePoint != null)
            {
                return _referencePoint.InverseTransformPoint(source.position);
            }

            return source.position;
        }

        private Quaternion GetSavedRotation(Transform source)
        {
            if (UsesLocalReference() && _referencePoint != null)
            {
                return Quaternion.Inverse(_referencePoint.rotation) * source.rotation;
            }

            return source.rotation;
        }

        private bool UsesLocalReference()
        {
            return string.Equals(_coordinateType, "local", StringComparison.OrdinalIgnoreCase);
        }

        private static string MakeSafeFileName(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return "hand_guide";
            }

            foreach (char invalidChar in Path.GetInvalidFileNameChars())
            {
                value = value.Replace(invalidChar, '_');
            }

            return value;
        }
    }
}
