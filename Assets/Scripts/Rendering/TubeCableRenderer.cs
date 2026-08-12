using UnityEngine;

namespace TryAR.Rendering
{
    [RequireComponent(typeof(MeshFilter))]
    [RequireComponent(typeof(MeshRenderer))]
    public class TubeCableRenderer : MonoBehaviour
    {
        [Header("Connection Points")]
        public Transform startPoint;
        public Transform endPoint;

        [Header("Cable Settings")]
        [Tooltip("ケーブルの滑らかさ（長さ方向の分割数）")]
        public int segments = 20;

        [Tooltip("断面の丸さ（円周方向の分割数）。6～8あれば十分丸く見えます")]
        public int crossSegments = 6; // QuestなどのモバイルVRなら6推奨（軽量）

        [Tooltip("ケーブルの太さ（半径）")]
        public float cableRadius = 0.005f; // 5mm

        [Tooltip("ケーブルのたわみ具合")]
        public float slackHeight = 0.5f;

        [Header("Performance Settings")]
        [Tooltip("この距離以上動いた時のみメッシュを更新（パフォーマンス最適化）")]
        [SerializeField] private float updateThreshold = 0.001f; // 1mm

        private MeshFilter _meshFilter;
        private Mesh _mesh;

        // 計算用の配列キャッシュ（メモリ確保を減らすため）
        private Vector3[] _curvePoints;
        private Vector3[] _vertices;
        private int[] _triangles;

        // Performance optimization: cache previous positions
        private Vector3 _previousStartPos;
        private Vector3 _previousEndPos;
        private bool _hasInitialized = false;

        void Awake()
        {
            EnsureMesh();
        }

        void OnEnable()
        {
            EnsureMesh();
            TryGenerateTubeMesh(force: true);
        }

        void Start()
        {
            EnsureMesh();
            TryGenerateTubeMesh(force: true);
        }

        void OnValidate()
        {
            segments = Mathf.Max(1, segments);
            crossSegments = Mathf.Max(3, crossSegments);
            cableRadius = Mathf.Max(0.0001f, cableRadius);
            updateThreshold = Mathf.Max(0f, updateThreshold);

            EnsureMesh();
            TryGenerateTubeMesh(force: true);
        }

        void Update()
        {
            TryGenerateTubeMesh(force: false);
        }

        private void TryGenerateTubeMesh(bool force)
        {
            if (startPoint == null || endPoint == null)
            {
                return;
            }

            EnsureMesh();

            if (_mesh == null)
            {
                return;
            }

            // Performance optimization: only update when endpoints have moved
            if (!force && !HasEndpointMoved())
            {
                return;
            }

            GenerateTubeMesh();

            // Cache current positions
            _previousStartPos = startPoint.position;
            _previousEndPos = endPoint.position;
            _hasInitialized = true;
        }

        private void EnsureMesh()
        {
            if (_meshFilter == null)
            {
                _meshFilter = GetComponent<MeshFilter>();
            }

            if (_meshFilter == null)
            {
                return;
            }

            if (_mesh == null)
            {
                // 必ずこのコンポーネント専用のメッシュを新規生成する。
                // sharedMesh を流用すると複数ケーブルが同一メッシュを共有し、
                // 片方の更新でもう片方の描画まで動いてしまう。
                _mesh = new Mesh();
                _mesh.name = $"{name}_TubeCableMesh";
                // ランタイム生成メッシュをシーン/プレハブに焼き込ませない（保存対象から除外）。
                _mesh.hideFlags = HideFlags.HideAndDontSave;
            }

            // 自前メッシュの割り当ては「再生時のみ」行う。
            // エディタ時に sharedMesh へ割り当てると、プレハブ差分としてシーンに
            // メッシュが焼き込まれ、複製したケーブル同士が同一メッシュを共有して
            // 片方の更新でもう片方の描画まで動く不具合の原因になる。
            if (Application.isPlaying && _meshFilter.sharedMesh != _mesh)
            {
                _meshFilter.sharedMesh = _mesh;
            }
        }

        private bool HasEndpointMoved()
        {
            // Always update on first frame
            if (!_hasInitialized) return true;

            // Check if either endpoint has moved beyond threshold
            float startDelta = Vector3.Distance(startPoint.position, _previousStartPos);
            float endDelta = Vector3.Distance(endPoint.position, _previousEndPos);

            return startDelta > updateThreshold || endDelta > updateThreshold;
        }

        private void GenerateTubeMesh()
        {
            // 1. ベジェ曲線の中心線を計算
            CalculateCurvePoints();

            // 2. メッシュの頂点と三角形を計算
            UpdateMeshGeometry();
        }

        private void CalculateCurvePoints()
        {
            if (_curvePoints == null || _curvePoints.Length != segments + 1)
            {
                _curvePoints = new Vector3[segments + 1];
            }

            Vector3 p0 = startPoint.position;
            Vector3 p2 = endPoint.position;

            // Use utility to calculate control point
            Vector3 p1 = BezierCurveUtility.CalculateControlPoint(p0, p2, slackHeight);

            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                _curvePoints[i] = BezierCurveUtility.CalculateQuadraticBezierPoint(t, p0, p1, p2);
            }
        }

        private void UpdateMeshGeometry()
        {
            int vertCount = (_curvePoints.Length) * (crossSegments + 1); // テクスチャの継ぎ目のため+1
            if (_vertices == null || _vertices.Length != vertCount)
            {
                _vertices = new Vector3[vertCount];
                // 三角形の数は (セグメント数) * (円周分割数) * 6 (四角形1つにつき三角形2つ=6頂点)
                int triCount = segments * crossSegments * 6;
                _triangles = new int[triCount];
            }

            int vertIndex = 0;
            int triIndex = 0;

            for (int i = 0; i < _curvePoints.Length; i++)
            {
                // 現在の点の位置
                Vector3 center = _curvePoints[i];

                // 向き（Rotation）の計算
                // 次の点へのベクトルを使う。最後の点は前の点からのベクトルを使う。
                Vector3 forward;
                if (i < _curvePoints.Length - 1)
                {
                    forward = (_curvePoints[i + 1] - center).normalized;
                }
                else
                {
                    forward = (center - _curvePoints[i - 1]).normalized;
                }

                // 向きがゼロになってしまう場合の安全策
                if (forward == Vector3.zero) forward = Vector3.forward;

                Quaternion rotation = Quaternion.LookRotation(forward);

                // 円周上の頂点を生成
                for (int j = 0; j <= crossSegments; j++)
                {
                    float angle = j * Mathf.PI * 2f / crossSegments;
                    // 円周上の点（ローカル）
                    float x = Mathf.Cos(angle) * cableRadius;
                    float y = Mathf.Sin(angle) * cableRadius;

                    // 回転を適用してワールド座標へ
                    Vector3 pos = center + rotation * new Vector3(x, y, 0);

                    _vertices[vertIndex] = transform.InverseTransformPoint(pos); // ローカル座標に変換して格納
                    vertIndex++;
                }
            }

            // 三角形インデックスの生成
            for (int i = 0; i < segments; i++)
            {
                for (int j = 0; j < crossSegments; j++)
                {
                    int start = i * (crossSegments + 1) + j;
                    int next = (i + 1) * (crossSegments + 1) + j;

                    /* * start --- start+1
                     * |           |
                     * next  ---  next+1
                     */

                    _triangles[triIndex++] = start;
                    _triangles[triIndex++] = next;
                    _triangles[triIndex++] = start + 1;

                    _triangles[triIndex++] = next;
                    _triangles[triIndex++] = next + 1;
                    _triangles[triIndex++] = start + 1;
                }
            }

            // メッシュ更新
            _mesh.Clear();
            _mesh.vertices = _vertices;
            _mesh.triangles = _triangles;
            _mesh.RecalculateNormals(); // 丸く見えるように法線を計算
            _mesh.RecalculateBounds();
        }
    }
}
