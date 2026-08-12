using System.Collections.Generic;
#if UNITY_EDITOR
using UnityEditor;
#endif
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TryAR.PlantUML
{
    [RequireComponent(typeof(RectTransform))]
    public class UnityConnectionDiagramRenderer : MonoBehaviour
    {
        private const string GeneratedObjectPrefix = "GeneratedDiagram_";

        [Header("Layout")]
        [SerializeField] private Vector2 _nodeSize = new Vector2(82f, 34f);
        [SerializeField] private Vector2 _cableLabelSize = new Vector2(118f, 24f);
        [SerializeField] private float _horizontalPadding = 24f;
        [SerializeField] private float _verticalPadding = 26f;
        [SerializeField] private float _lineThickness = 3f;
        [SerializeField] private float _labelOffset = 26f;

        [Header("Style")]
        [SerializeField] private Color _backgroundColor = Color.white;
        [SerializeField] private Color _nodeFillColor = Color.white;
        [SerializeField] private Color _nodeBorderColor = new Color(0.35f, 0.35f, 0.35f, 1f);
        [SerializeField] private Color _lineColor = new Color(0.15f, 0.15f, 0.15f, 1f);
        [SerializeField] private Color _labelBackgroundColor = new Color(1f, 1f, 1f, 0.9f);
        [SerializeField] private Color _textColor = new Color(0.12f, 0.12f, 0.12f, 1f);
        [SerializeField] private TMP_FontAsset _preferredFontAsset;
        [SerializeField] private string _preferredFontResourcePath = "Fonts/NotoSansJP-Medium SDF";

        private readonly Dictionary<string, RectTransform> _nodeRects = new Dictionary<string, RectTransform>();
        private RectTransform _rectTransform;
        private RawImage _rawImage;
        private TMP_FontAsset _fontAsset;
        private bool _hasRenderableContent;
        private Vector2 _activeNodeSize;
        private Vector2 _activeCableLabelSize;

        public bool HasRenderableContent => _hasRenderableContent;

        private void Awake()
        {
            CacheReferences();
        }

        public void RenderPlantUML(string plantUmlCode)
        {
            CacheReferences();
            ClearGeneratedObjects();

            if (_rawImage != null)
            {
                _rawImage.texture = null;
                _rawImage.color = _backgroundColor;
            }

            ParsedPlantUMLDiagram diagram = PlantUMLDiagramParser.Parse(plantUmlCode);
            if (diagram.Nodes.Count == 0)
            {
                _hasRenderableContent = false;
                DrawStatusText("接続情報がありません");
                return;
            }

            List<ParsedPlantUMLNode> orderedNodes = BuildConnectionOrder(diagram);
            DrawNodes(orderedNodes);
            DrawConnections(diagram);
            _hasRenderableContent = true;

            if (diagram.Connections.Count == 0 || diagram.HasNoConnectionsNote)
            {
                DrawStatusText("接続はまだありません", new Vector2(0f, -8f));
            }
        }

        public void Clear()
        {
            CacheReferences();
            ClearGeneratedObjects();
            _hasRenderableContent = false;
        }

        private void CacheReferences()
        {
            if (_rectTransform == null)
            {
                _rectTransform = GetComponent<RectTransform>();
            }

            if (_rawImage == null)
            {
                _rawImage = GetComponent<RawImage>();
            }

            if (_fontAsset == null)
            {
                _fontAsset = ResolveFontAsset();
            }
        }

        private TMP_FontAsset ResolveFontAsset()
        {
            if (_preferredFontAsset != null)
            {
                return _preferredFontAsset;
            }

            TMP_FontAsset resourceFont = Resources.Load<TMP_FontAsset>(_preferredFontResourcePath);
            if (resourceFont != null)
            {
                return resourceFont;
            }

#if UNITY_EDITOR
            TMP_FontAsset editorFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Resources/Fonts/NotoSansJP-Medium SDF.asset");
            if (editorFont != null)
            {
                return editorFont;
            }
#endif

            return TMP_Settings.defaultFontAsset != null
                ? TMP_Settings.defaultFontAsset
                : Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        }

        private List<ParsedPlantUMLNode> BuildConnectionOrder(ParsedPlantUMLDiagram diagram)
        {
            var byAlias = new Dictionary<string, ParsedPlantUMLNode>();
            foreach (ParsedPlantUMLNode node in diagram.Nodes)
            {
                byAlias[node.Alias] = node;
            }

            var ordered = new List<ParsedPlantUMLNode>();
            var added = new HashSet<string>();

            foreach (ParsedPlantUMLConnection connection in diagram.Connections)
            {
                AddNodeIfPresent(connection.SourceAlias, byAlias, ordered, added);
                AddNodeIfPresent(connection.TargetAlias, byAlias, ordered, added);
            }

            foreach (ParsedPlantUMLNode node in diagram.Nodes)
            {
                if (added.Add(node.Alias))
                {
                    ordered.Add(node);
                }
            }

            return ordered;
        }

        private void AddNodeIfPresent(
            string alias,
            IReadOnlyDictionary<string, ParsedPlantUMLNode> byAlias,
            List<ParsedPlantUMLNode> ordered,
            HashSet<string> added)
        {
            if (string.IsNullOrEmpty(alias) || alias == "UnconnectedEnd" || !byAlias.ContainsKey(alias))
            {
                return;
            }

            if (added.Add(alias))
            {
                ordered.Add(byAlias[alias]);
            }
        }

        private void DrawNodes(List<ParsedPlantUMLNode> nodes)
        {
            _nodeRects.Clear();

            float width = Mathf.Max(1f, _rectTransform.rect.width);
            float height = Mathf.Max(1f, _rectTransform.rect.height);
            int columnCount = GetColumnCount(nodes.Count);
            int rowCount = Mathf.CeilToInt(nodes.Count / (float)columnCount);
            float usableWidth = Mathf.Max(_nodeSize.x, width - (_horizontalPadding * 2f));
            float usableHeight = Mathf.Max(_nodeSize.y, height - (_verticalPadding * 2f));
            float cellWidth = usableWidth / columnCount;
            float cellHeight = usableHeight / rowCount;
            _activeNodeSize = CalculateNodeSize(cellWidth, cellHeight);
            _activeCableLabelSize = CalculateCableLabelSize(cellWidth, cellHeight);

            for (int i = 0; i < nodes.Count; i++)
            {
                ParsedPlantUMLNode node = nodes[i];
                int row = i / columnCount;
                int column = i % columnCount;
                float x = -usableWidth * 0.5f + cellWidth * (column + 0.5f);
                float y = usableHeight * 0.5f - cellHeight * (row + 0.5f);
            RectTransform nodeRect = CreateNode(node, new Vector2(x, y));
            _nodeRects[node.Alias] = nodeRect;
        }
        }

        private int GetColumnCount(int nodeCount)
        {
            if (nodeCount <= 1)
            {
                return 1;
            }

            if (nodeCount <= 4)
            {
                return 2;
            }

            return Mathf.CeilToInt(Mathf.Sqrt(nodeCount));
        }

        private Vector2 CalculateNodeSize(float cellWidth, float cellHeight)
        {
            float width = Mathf.Clamp(cellWidth * 0.68f, _nodeSize.x, 168f);
            float height = Mathf.Clamp(cellHeight * 0.36f, _nodeSize.y, 58f);
            return new Vector2(width, height);
        }

        private Vector2 CalculateCableLabelSize(float cellWidth, float cellHeight)
        {
            float width = Mathf.Clamp(cellWidth * 0.86f, _cableLabelSize.x, 210f);
            float height = Mathf.Clamp(cellHeight * 0.3f, _cableLabelSize.y, 44f);
            return new Vector2(width, height);
        }

        private RectTransform CreateNode(ParsedPlantUMLNode node, Vector2 anchoredPosition)
        {
            GameObject nodeObject = CreateChild("Node");
            RectTransform rect = nodeObject.GetComponent<RectTransform>();
            rect.sizeDelta = _activeNodeSize;
            rect.anchoredPosition = anchoredPosition;

            Image fill = nodeObject.AddComponent<Image>();
            fill.color = _nodeFillColor;

            Outline outline = nodeObject.AddComponent<Outline>();
            outline.effectColor = _nodeBorderColor;
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            string displayText = FormatNodeLabel(node.Label);
            if (!string.IsNullOrWhiteSpace(node.Ports) && node.Ports != "-")
            {
                displayText += $"\n[{node.Ports}]";
            }

            TextMeshProUGUI text = CreateText(nodeObject.transform, "Label", displayText, 20, FontStyles.Bold);
            text.alignment = TextAlignmentOptions.Center;
            text.enableWordWrapping = true;
            StretchToParent(text.rectTransform, new Vector2(4f, 2f));

            return rect;
        }

        private string FormatNodeLabel(string label)
        {
            if (string.IsNullOrWhiteSpace(label))
            {
                return label;
            }

            string normalized = label.Replace("_", " ");
            normalized = normalized.Replace("Wi-FiRouter", "Wi-Fi\nRouter");
            normalized = normalized.Replace("Wi-fiRouter", "Wi-Fi\nRouter");
            normalized = normalized.Replace("Wi-Fi Router", "Wi-Fi\nRouter");
            normalized = normalized.Replace("PC 1", "PC");
            return normalized;
        }

        private void DrawConnections(ParsedPlantUMLDiagram diagram)
        {
            foreach (ParsedPlantUMLConnection connection in diagram.Connections)
            {
                if (!_nodeRects.TryGetValue(connection.SourceAlias, out RectTransform source) ||
                    !_nodeRects.TryGetValue(connection.TargetAlias, out RectTransform target))
                {
                    continue;
                }

                Vector2 start = source.anchoredPosition;
                Vector2 end = target.anchoredPosition;
                GetTrimmedLinePoints(start, end, out Vector2 lineStart, out Vector2 lineEnd);
                DrawLine(lineStart, lineEnd, connection.IsPartial);

                if (!string.IsNullOrWhiteSpace(connection.Label))
                {
                    DrawCableLabel(connection.Label, CalculateCableLabelPosition(lineStart, lineEnd));
                }
            }
        }

        private void GetTrimmedLinePoints(Vector2 start, Vector2 end, out Vector2 lineStart, out Vector2 lineEnd)
        {
            Vector2 direction = end - start;
            if (direction.sqrMagnitude < 0.001f)
            {
                lineStart = start;
                lineEnd = end;
                return;
            }

            Vector2 normalized = direction.normalized;
            float trimX = Mathf.Abs(normalized.x) * _activeNodeSize.x * 0.5f;
            float trimY = Mathf.Abs(normalized.y) * _activeNodeSize.y * 0.5f;
            float trim = Mathf.Min(direction.magnitude * 0.35f, Mathf.Max(trimX, trimY));
            lineStart = start + normalized * trim;
            lineEnd = end - normalized * trim;
        }

        private Vector2 CalculateCableLabelPosition(Vector2 start, Vector2 end)
        {
            Vector2 midpoint = (start + end) * 0.5f;
            Vector2 direction = end - start;
            Vector2 normal = direction.sqrMagnitude > 0.001f
                ? new Vector2(-direction.y, direction.x).normalized
                : Vector2.up;

            if (normal.y < 0f)
            {
                normal *= -1f;
            }

            Vector2 position = midpoint + normal * _labelOffset;
            position = PushLabelOutsideNodes(position, start, end);
            float halfWidth = Mathf.Max(1f, _rectTransform.rect.width) * 0.5f;
            float halfHeight = Mathf.Max(1f, _rectTransform.rect.height) * 0.5f;
            position.x = Mathf.Clamp(position.x, -halfWidth + _activeCableLabelSize.x * 0.5f, halfWidth - _activeCableLabelSize.x * 0.5f);
            position.y = Mathf.Clamp(position.y, -halfHeight + _activeCableLabelSize.y * 0.5f, halfHeight - _activeCableLabelSize.y * 0.5f);
            return position;
        }

        private Vector2 PushLabelOutsideNodes(Vector2 position, Vector2 start, Vector2 end)
        {
            Rect labelRect = RectFromCenter(position, _activeCableLabelSize);
            int guard = 0;

            while (IntersectsAnyNode(labelRect) && guard < 12)
            {
                Vector2 midpoint = (start + end) * 0.5f;
                Vector2 awayFromPanelCenter = midpoint.sqrMagnitude > 0.001f ? midpoint.normalized : Vector2.up;
                Vector2 direction = Mathf.Abs(end.x - start.x) >= Mathf.Abs(end.y - start.y)
                    ? Vector2.down
                    : Vector2.right * (awayFromPanelCenter.x >= 0f ? -1f : 1f);

                position += direction * 12f;
                labelRect = RectFromCenter(position, _activeCableLabelSize);
                guard++;
            }

            return position;
        }

        private bool IntersectsAnyNode(Rect labelRect)
        {
            foreach (RectTransform nodeRect in _nodeRects.Values)
            {
                if (nodeRect == null)
                {
                    continue;
                }

                Rect nodeBounds = RectFromCenter(
                    nodeRect.anchoredPosition,
                    nodeRect.sizeDelta + new Vector2(10f, 8f));

                if (labelRect.Overlaps(nodeBounds))
                {
                    return true;
                }
            }

            return false;
        }

        private Rect RectFromCenter(Vector2 center, Vector2 size)
        {
            return new Rect(center - size * 0.5f, size);
        }

        private void DrawLine(Vector2 start, Vector2 end, bool isPartial)
        {
            GameObject lineObject = CreateChild(isPartial ? "PartialLine" : "Line");
            lineObject.transform.SetAsFirstSibling();

            RectTransform rect = lineObject.GetComponent<RectTransform>();
            Vector2 direction = end - start;
            float length = direction.magnitude;
            rect.sizeDelta = new Vector2(length, _lineThickness);
            rect.anchoredPosition = (start + end) * 0.5f;
            rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);

            Image line = lineObject.AddComponent<Image>();
            line.color = isPartial ? new Color(_lineColor.r, _lineColor.g, _lineColor.b, 0.45f) : _lineColor;
        }

        private void DrawCableLabel(string label, Vector2 position)
        {
            GameObject labelObject = CreateChild("CableLabel");
            RectTransform rect = labelObject.GetComponent<RectTransform>();
            rect.sizeDelta = _activeCableLabelSize;
            rect.anchoredPosition = position;

            Image background = labelObject.AddComponent<Image>();
            background.color = _labelBackgroundColor;

            TextMeshProUGUI text = CreateText(labelObject.transform, "Text", FormatConnectionLabelForDisplay(label), 16, FontStyles.Bold);
            text.alignment = TextAlignmentOptions.Center;
            text.enableWordWrapping = true;
            StretchToParent(text.rectTransform, new Vector2(4f, 1f));
        }

        private string FormatConnectionLabelForDisplay(string label)
        {
            if (string.IsNullOrWhiteSpace(label))
            {
                return label;
            }

            return label.Replace(" / ", "\n");
        }

        private void DrawStatusText(string message)
        {
            DrawStatusText(message, Vector2.zero);
        }

        private void DrawStatusText(string message, Vector2 offset)
        {
            GameObject statusObject = CreateChild("StatusText");
            RectTransform rect = statusObject.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(240f, 36f);
            rect.anchoredPosition = offset;

            TextMeshProUGUI text = statusObject.AddComponent<TextMeshProUGUI>();
            ApplyTextDefaults(text, 18, FontStyles.Normal);
            text.text = message;
            text.alignment = TextAlignmentOptions.Center;
        }

        private TextMeshProUGUI CreateText(Transform parent, string name, string value, int size, FontStyles style)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform));
            textObject.transform.SetParent(parent, false);

            TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
            ApplyTextDefaults(text, size, style);
            text.text = value;
            return text;
        }

        private void ApplyTextDefaults(TextMeshProUGUI text, int size, FontStyles style)
        {
            if (_fontAsset != null)
            {
                text.font = _fontAsset;
            }

            text.fontSize = size;
            text.fontSizeMin = Mathf.Max(7, size - 5);
            text.fontSizeMax = size;
            text.fontStyle = style;
            text.color = _textColor;
            text.enableAutoSizing = true;
            text.enableWordWrapping = false;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.extraPadding = true;
            text.raycastTarget = false;
        }

        private GameObject CreateChild(string suffix)
        {
            GameObject child = new GameObject($"{GeneratedObjectPrefix}{suffix}", typeof(RectTransform));
            child.transform.SetParent(transform, false);

            RectTransform rect = child.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.localScale = Vector3.one;
            return child;
        }

        private void StretchToParent(RectTransform rect, Vector2 padding)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = padding;
            rect.offsetMax = -padding;
        }

        private void ClearGeneratedObjects()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (!child.name.StartsWith(GeneratedObjectPrefix))
                {
                    continue;
                }

                if (Application.isPlaying)
                {
                    Destroy(child.gameObject);
                }
                else
                {
                    DestroyImmediate(child.gameObject);
                }
            }

            _nodeRects.Clear();
        }
    }
}
