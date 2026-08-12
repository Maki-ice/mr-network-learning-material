using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Rendering;

namespace TryAR.Tutorial
{
    public sealed class GhostHandPlayer : MonoBehaviour
    {
        [Header("Guide Data")]
        [SerializeField] private string _streamingAssetsFolder = "HandGuides";
        [SerializeField] private bool _loopPlayback;
        [SerializeField] private bool _hideWhenStopped = true;

        [Header("Marker Transforms")]
        [SerializeField] private Transform _wristMarker;
        [SerializeField] private Transform _thumbTipMarker;
        [SerializeField] private Transform _indexTipMarker;
        [SerializeField] private LineRenderer _thumbLine;
        [SerializeField] private LineRenderer _indexLine;

        [Header("Reference Points")]
        [SerializeField] private Transform _referenceRoot;
        [SerializeField] private List<NamedReferencePoint> _referencePoints = new List<NamedReferencePoint>();

        [Header("Visuals")]
        [SerializeField] private Material _ghostMaterial;
        [SerializeField] private Color _ghostColor = new Color(0.15f, 0.85f, 1f, 0.35f);
        [SerializeField] private float _wristMarkerScale = 0.05f;
        [SerializeField] private float _fingerMarkerScale = 0.03f;
        [SerializeField] private float _lineWidth = 0.012f;

        private HandGuideData _currentGuide;
        private Transform _currentReferencePoint;
        private float _elapsedSeconds;
        private float _durationSeconds;
        private bool _isPlaying;
        private Material _runtimeMaterial;

        public bool IsPlaying => _isPlaying;
        public string CurrentGuideId => _currentGuide != null ? _currentGuide.guideId : string.Empty;

        private void Awake()
        {
            EnsureVisuals();
            SetVisible(false);
        }

        private void Update()
        {
            if (!_isPlaying || _currentGuide == null)
            {
                return;
            }

            _elapsedSeconds += Time.deltaTime;

            if (!_loopPlayback && _durationSeconds > 0f && _elapsedSeconds >= _durationSeconds)
            {
                EvaluateAt(_durationSeconds);
                _isPlaying = false;
                return;
            }

            EvaluateAt(_elapsedSeconds);
        }

        public void ConfigureMarkers(Transform wrist, Transform thumbTip, Transform indexTip)
        {
            _wristMarker = wrist;
            _thumbTipMarker = thumbTip;
            _indexTipMarker = indexTip;
            EnsureLines();
        }

        public void RegisterReferencePoint(string referenceName, Transform referencePoint)
        {
            if (string.IsNullOrWhiteSpace(referenceName) || referencePoint == null)
            {
                return;
            }

            NamedReferencePoint existing = _referencePoints.Find(entry => entry != null && entry.name == referenceName);
            if (existing != null)
            {
                existing.transform = referencePoint;
                return;
            }

            _referencePoints.Add(new NamedReferencePoint
            {
                name = referenceName,
                transform = referencePoint
            });
        }

        public bool Play(string guideId)
        {
            if (string.IsNullOrWhiteSpace(guideId))
            {
                Debug.LogWarning("[GhostHandPlayer] Cannot play an empty guide id.");
                return false;
            }

            string path = BuildStreamingAssetsPath(guideId);
            if (File.Exists(path))
            {
                return PlayFromJson(File.ReadAllText(path), _loopPlayback);
            }

            if (Application.streamingAssetsPath.Contains("://") || Application.streamingAssetsPath.Contains("jar:"))
            {
                StartCoroutine(LoadAndPlayFromStreamingAssets(path));
                return true;
            }

            string discoveredPath = FindGuidePathById(guideId);
            if (!string.IsNullOrEmpty(discoveredPath))
            {
                return PlayFromJson(File.ReadAllText(discoveredPath), _loopPlayback);
            }

            Debug.LogWarning($"[GhostHandPlayer] Guide JSON was not found for id '{guideId}' at {path}");
            return false;
        }

        public bool PlayFromJson(string json, bool loop)
        {
            if (!TryDeserialize(json, out HandGuideData guide))
            {
                return false;
            }

            _currentGuide = guide;
            _currentReferencePoint = ResolveReferencePoint(guide.referencePoint);
            _elapsedSeconds = 0f;
            _durationSeconds = CalculateDuration(guide);
            _loopPlayback = loop;
            _isPlaying = true;

            EnsureVisuals();
            SetVisible(true);
            return EvaluateAt(0f);
        }

        public void Stop()
        {
            _isPlaying = false;
            if (_hideWhenStopped)
            {
                SetVisible(false);
            }
        }

        public bool EvaluateAt(float timeSeconds)
        {
            if (_currentGuide == null || _currentGuide.frames == null || _currentGuide.frames.Length == 0)
            {
                return false;
            }

            float sampleTime = timeSeconds;
            if (_loopPlayback && _durationSeconds > 0f)
            {
                sampleTime %= _durationSeconds;
            }

            SampleFrames(_currentGuide.frames, sampleTime, out HandGuideFrame from, out HandGuideFrame to, out float t);

            Vector3 wristPosition = Vector3.Lerp(
                HandGuideVectorUtility.ToVector3(from.wristPosition),
                HandGuideVectorUtility.ToVector3(to.wristPosition),
                t);
            Quaternion wristRotation = Quaternion.Slerp(
                HandGuideVectorUtility.ToQuaternion(from.wristRotation),
                HandGuideVectorUtility.ToQuaternion(to.wristRotation),
                t);
            Vector3 thumbPosition = Vector3.Lerp(
                HandGuideVectorUtility.ToVector3(from.thumbTipPosition),
                HandGuideVectorUtility.ToVector3(to.thumbTipPosition),
                t);
            Vector3 indexPosition = Vector3.Lerp(
                HandGuideVectorUtility.ToVector3(from.indexTipPosition),
                HandGuideVectorUtility.ToVector3(to.indexTipPosition),
                t);

            ApplyPose(wristPosition, wristRotation, thumbPosition, indexPosition);
            return true;
        }

        public static bool TryDeserialize(string json, out HandGuideData guide)
        {
            guide = null;
            if (string.IsNullOrWhiteSpace(json))
            {
                Debug.LogWarning("[GhostHandPlayer] Guide JSON is empty.");
                return false;
            }

            try
            {
                guide = JsonUtility.FromJson<HandGuideData>(json);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[GhostHandPlayer] Failed to parse guide JSON: {ex.Message}");
                return false;
            }

            if (guide == null || guide.frames == null || guide.frames.Length == 0)
            {
                Debug.LogWarning("[GhostHandPlayer] Guide JSON does not contain frames.");
                return false;
            }

            return true;
        }

        private IEnumerator LoadAndPlayFromStreamingAssets(string path)
        {
            using UnityWebRequest request = UnityWebRequest.Get(path);
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning($"[GhostHandPlayer] Failed to load guide JSON from StreamingAssets: {request.error}");
                yield break;
            }

            PlayFromJson(request.downloadHandler.text, _loopPlayback);
        }

        private void ApplyPose(Vector3 wristPosition, Quaternion wristRotation, Vector3 thumbPosition, Vector3 indexPosition)
        {
            bool useLocalReference = string.Equals(_currentGuide.coordinateType, "local", StringComparison.OrdinalIgnoreCase)
                && _currentReferencePoint != null;

            if (useLocalReference)
            {
                wristPosition = _currentReferencePoint.TransformPoint(wristPosition);
                wristRotation = _currentReferencePoint.rotation * wristRotation;
                thumbPosition = _currentReferencePoint.TransformPoint(thumbPosition);
                indexPosition = _currentReferencePoint.TransformPoint(indexPosition);
            }

            if (_wristMarker != null)
            {
                _wristMarker.SetPositionAndRotation(wristPosition, wristRotation);
            }

            if (_thumbTipMarker != null)
            {
                _thumbTipMarker.position = thumbPosition;
            }

            if (_indexTipMarker != null)
            {
                _indexTipMarker.position = indexPosition;
            }

            UpdateLines();
        }

        private Transform ResolveReferencePoint(string referenceName)
        {
            if (string.IsNullOrWhiteSpace(referenceName))
            {
                return _referenceRoot;
            }

            foreach (NamedReferencePoint entry in _referencePoints)
            {
                if (entry != null && entry.transform != null && entry.name == referenceName)
                {
                    return entry.transform;
                }
            }

            Transform child = _referenceRoot != null ? _referenceRoot.Find(referenceName) : null;
            if (child != null)
            {
                return child;
            }

            GameObject found = GameObject.Find(referenceName);
            if (found != null)
            {
                return found.transform;
            }

            Debug.LogWarning($"[GhostHandPlayer] Reference point '{referenceName}' was not found. Replaying as world-space coordinates.");
            return null;
        }

        private string BuildStreamingAssetsPath(string guideId)
        {
            return Path.Combine(Application.streamingAssetsPath, _streamingAssetsFolder, $"{guideId}.json").Replace("\\", "/");
        }

        private string FindGuidePathById(string guideId)
        {
            string folder = Path.Combine(Application.streamingAssetsPath, _streamingAssetsFolder);
            if (!Directory.Exists(folder))
            {
                return string.Empty;
            }

            foreach (string path in Directory.GetFiles(folder, "*.json"))
            {
                if (TryDeserialize(File.ReadAllText(path), out HandGuideData guide) && guide.guideId == guideId)
                {
                    return path;
                }
            }

            return string.Empty;
        }

        private static float CalculateDuration(HandGuideData guide)
        {
            if (guide.frames == null || guide.frames.Length == 0)
            {
                return 0f;
            }

            float lastFrameTime = Mathf.Max(0f, guide.frames[guide.frames.Length - 1].time);
            if (lastFrameTime > 0f)
            {
                return lastFrameTime;
            }

            return guide.fps > 0 ? (guide.frames.Length - 1) / (float)guide.fps : 0f;
        }

        private static void SampleFrames(HandGuideFrame[] frames, float timeSeconds, out HandGuideFrame from, out HandGuideFrame to, out float t)
        {
            from = frames[0];
            to = frames[0];
            t = 0f;

            if (frames.Length == 1 || timeSeconds <= frames[0].time)
            {
                return;
            }

            for (int i = 1; i < frames.Length; i++)
            {
                if (timeSeconds <= frames[i].time)
                {
                    from = frames[i - 1];
                    to = frames[i];
                    float span = Mathf.Max(0.0001f, to.time - from.time);
                    t = Mathf.Clamp01((timeSeconds - from.time) / span);
                    return;
                }
            }

            from = frames[frames.Length - 1];
            to = from;
        }

        private void EnsureVisuals()
        {
            Material material = GetOrCreateMaterial();
            _wristMarker = EnsureMarker(_wristMarker, "GhostWrist", _wristMarkerScale, material);
            _thumbTipMarker = EnsureMarker(_thumbTipMarker, "GhostThumbTip", _fingerMarkerScale, material);
            _indexTipMarker = EnsureMarker(_indexTipMarker, "GhostIndexTip", _fingerMarkerScale, material);
            EnsureLines();
        }

        private Transform EnsureMarker(Transform marker, string markerName, float scale, Material material)
        {
            if (marker != null)
            {
                ApplyMaterial(marker, material);
                return marker;
            }

            GameObject markerObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            markerObject.name = markerName;
            markerObject.transform.SetParent(transform, false);
            markerObject.transform.localScale = Vector3.one * scale;

            Collider markerCollider = markerObject.GetComponent<Collider>();
            if (markerCollider != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(markerCollider);
                }
                else
                {
                    DestroyImmediate(markerCollider);
                }
            }

            ApplyMaterial(markerObject.transform, material);
            return markerObject.transform;
        }

        private void EnsureLines()
        {
            Material material = GetOrCreateMaterial();
            _thumbLine = EnsureLine(_thumbLine, "GhostThumbLine", material);
            _indexLine = EnsureLine(_indexLine, "GhostIndexLine", material);
            UpdateLines();
        }

        private LineRenderer EnsureLine(LineRenderer line, string lineName, Material material)
        {
            if (line == null)
            {
                GameObject lineObject = new GameObject(lineName);
                lineObject.transform.SetParent(transform, false);
                line = lineObject.AddComponent<LineRenderer>();
            }

            line.useWorldSpace = true;
            line.positionCount = 2;
            line.startWidth = _lineWidth;
            line.endWidth = _lineWidth;
            line.material = material;
            line.startColor = _ghostColor;
            line.endColor = _ghostColor;
            return line;
        }

        private void UpdateLines()
        {
            SetLinePositions(_thumbLine, _wristMarker, _thumbTipMarker);
            SetLinePositions(_indexLine, _wristMarker, _indexTipMarker);
        }

        private static void SetLinePositions(LineRenderer line, Transform start, Transform end)
        {
            if (line == null || start == null || end == null)
            {
                return;
            }

            line.positionCount = 2;
            line.SetPosition(0, start.position);
            line.SetPosition(1, end.position);
        }

        private void SetVisible(bool visible)
        {
            SetTransformVisible(_wristMarker, visible);
            SetTransformVisible(_thumbTipMarker, visible);
            SetTransformVisible(_indexTipMarker, visible);

            if (_thumbLine != null)
            {
                _thumbLine.enabled = visible;
            }

            if (_indexLine != null)
            {
                _indexLine.enabled = visible;
            }
        }

        private static void SetTransformVisible(Transform marker, bool visible)
        {
            if (marker != null)
            {
                marker.gameObject.SetActive(visible);
            }
        }

        private void ApplyMaterial(Transform target, Material material)
        {
            Renderer renderer = target.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
            }
        }

        private Material GetOrCreateMaterial()
        {
            if (_ghostMaterial != null)
            {
                return _ghostMaterial;
            }

            if (_runtimeMaterial != null)
            {
                return _runtimeMaterial;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            _runtimeMaterial = new Material(shader != null ? shader : Shader.Find("Sprites/Default"));
            _runtimeMaterial.name = "GhostHandRuntimeMaterial";
            _runtimeMaterial.color = _ghostColor;
            ConfigureTransparentMaterial(_runtimeMaterial);
            return _runtimeMaterial;
        }

        private void ConfigureTransparentMaterial(Material material)
        {
            if (material == null)
            {
                return;
            }

            material.color = _ghostColor;
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", _ghostColor);
            }

            if (material.HasProperty("_Surface"))
            {
                material.SetFloat("_Surface", 1f);
            }

            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
        }
    }
}
