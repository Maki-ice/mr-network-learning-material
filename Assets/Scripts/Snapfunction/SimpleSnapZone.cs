using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using Oculus.Interaction;

namespace TryAR.Snap
{
    /// <summary>
    /// スナップゾーン: オブジェクトをこのゾーンにスナップさせる
    /// SnapZoneManagerと連携して、最も近いゾーンのみにゴーストを表示する
    /// (Trigger判定版: BoxCollider の Trigger 内にある候補を扱う)
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    [RequireComponent(typeof(BoxCollider))]
    public class SimpleSnapZone : MonoBehaviour
    {
        [System.Serializable]
        public class SnapConfig
        {
            [Tooltip("許可するオブジェクトの種類を選択")]
            public EquipmentType allowedType;
            [Tooltip("このタイプに対応するゴースト（ガイド）オブジェクト")]
            public GameObject visualGhost;
            [Tooltip("このタイプ専用のスナップ位置（未設定の場合はVisualGhostの位置を使用）")]
            public Transform snapTarget;
            [Tooltip("【追加】スナップ位置の微調整 (表示上のズレ修正用ローカルオフセット)")]
            public Vector3 positionOffset = Vector3.zero;
            [Tooltip("【追加】スナップ回転の微調整 (オイラー角)")]
            public Vector3 rotationOffset = Vector3.zero;
        }

        [Header("Configuration")]
        public List<SnapConfig> allowedObjects = new List<SnapConfig>();

        [Header("Settings")]
        public Transform snapTargetTransform;
        public float snapDuration = 0.2f;

        [Header("Audio Settings")]
        public AudioClip snapSound;

        // --- 公開プロパティ ---
        /// <summary>現在スナップされているオブジェクト</summary>
        public Grabbable CurrentGrabbable => _snappedGrabbable;

        /// <summary>このゾーンが占有されているか（スナップ済みオブジェクトがあるか）</summary>
        public bool IsOccupied => _snappedGrabbable != null;

        // --- プライベートフィールド ---
        private Grabbable _snappedGrabbable;      // スナップ済みのオブジェクト
        private SnapObjectType _snappedObjectType;
        private GameObject _activeGhost;           // 現在表示中のゴースト
        private SnapConfig _currentGhostConfig;    // 現在のゴースト設定
        private bool _isSnapping = false;
        private Coroutine _snapCoroutine;
        private AudioSource _audioSource;
        private readonly Dictionary<SnapObjectType, int> _objectsInZone = new Dictionary<SnapObjectType, int>();

        private void Start()
        {
            _audioSource = GetComponent<AudioSource>();
            BoxCollider snapTrigger = GetComponent<BoxCollider>();
            if (snapTrigger != null)
            {
                snapTrigger.isTrigger = true;
            }

            // 全ゴーストを非表示に初期化
            foreach (var config in allowedObjects)
            {
                if (config.visualGhost != null)
                {
                    config.visualGhost.SetActive(false);
                }
            }
        }

        // --- 距離ベース方式: SnapZoneManager への自己登録 ---

        private void OnEnable()
        {
            if (SnapZoneManager.Instance != null)
            {
                SnapZoneManager.Instance.RegisterSnapZone(this);
            }
        }

        private void OnDisable()
        {
            if (SnapZoneManager.Instance != null)
            {
                SnapZoneManager.Instance.UnregisterSnapZone(this);
            }

            _objectsInZone.Clear();
        }

        // --- Trigger Events ---
        // BoxCollider(IsTrigger) に入っている SnapObjectType を候補として記録します。

        // --- 公開メソッド (SnapZoneManagerから呼ばれる) ---

        /// <summary>
        /// 指定タイプのオブジェクトを受け入れ可能かチェック
        /// </summary>
        public bool ContainsObject(SnapObjectType snapObject)
        {
            return snapObject != null && _objectsInZone.ContainsKey(snapObject);
        }

        private void OnTriggerEnter(Collider other)
        {
            SnapObjectType snapObject = other.GetComponentInParent<SnapObjectType>();
            if (snapObject == null || !CanAcceptType(snapObject.objectType)) return;

            if (_objectsInZone.ContainsKey(snapObject))
            {
                _objectsInZone[snapObject]++;
            }
            else
            {
                _objectsInZone.Add(snapObject, 1);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            SnapObjectType snapObject = other.GetComponentInParent<SnapObjectType>();
            if (snapObject == null || !_objectsInZone.ContainsKey(snapObject)) return;

            _objectsInZone[snapObject]--;
            if (_objectsInZone[snapObject] <= 0)
            {
                _objectsInZone.Remove(snapObject);
            }
        }

        public bool CanAcceptType(EquipmentType type)
        {
            return allowedObjects.Exists(c => c.allowedType == type);
        }

        /// <summary>
        /// 指定タイプのスナップターゲットTransformを取得
        /// </summary>
        public Transform GetSnapTargetForType(EquipmentType type)
        {
            SnapConfig config = allowedObjects.Find(c => c.allowedType == type);
            // 優先度 1: ConfigのSnapTarget
            if (config != null && config.snapTarget != null)
            {
                return config.snapTarget;
            }
            // 優先度 2: ゴーストの位置 (便利機能)
            if (config != null && config.visualGhost != null)
            {
                return config.visualGhost.transform;
            }
            // 優先度 3: デフォルトのSnapTarget
            return snapTargetTransform;
        }

        /// <summary>
        /// 指定タイプのゴーストを表示
        /// </summary>
        public void ShowGhostForType(EquipmentType type)
        {
            // 既存のゴーストを非表示
            HideGhost();

            SnapConfig config = allowedObjects.Find(c => c.allowedType == type);
            if (config != null && config.visualGhost != null)
            {
                config.visualGhost.SetActive(true);
                _activeGhost = config.visualGhost;
                _currentGhostConfig = config;
            }
        }

        /// <summary>
        /// 現在のゴーストを非表示
        /// </summary>
        public void HideGhost()
        {
            if (_activeGhost != null)
            {
                _activeGhost.SetActive(false);
                _activeGhost = null;
            }
            _currentGhostConfig = null;
        }

        /// <summary>
        /// オブジェクトをこのゾーンにスナップする（SnapZoneManagerから呼ばれる）
        /// </summary>
        public void TrySnapObject(SnapObjectType snapObject)
        {
            if (IsOccupied || _isSnapping) return;

            Grabbable grabbable = snapObject.GetComponent<Grabbable>();
            if (grabbable == null) return;

            SnapConfig config = allowedObjects.Find(c => c.allowedType == snapObject.objectType);
            if (config == null) return;

            // スナップ実行
            _snappedGrabbable = grabbable;
            _snappedObjectType = snapObject;

            // イベント登録（再度掴んだ時の解除用）
            _snappedGrabbable.WhenPointerEventRaised += HandleSnappedObjectPointerEvent;

            // ゴースト非表示
            HideGhost();

            // 効果音再生
            if (snapSound != null && _audioSource != null)
            {
                _audioSource.PlayOneShot(snapSound);
            }

            // スナップアニメーション開始
            if (_snapCoroutine != null) StopCoroutine(_snapCoroutine);
            _snapCoroutine = StartCoroutine(MoveToSnapTarget(snapObject.objectType));
        }

        /// <summary>
        /// スナップされているオブジェクトを解除する
        /// </summary>
        public void ReleaseSnappedObject()
        {
            if (_snappedGrabbable == null) return;

            _snappedGrabbable.WhenPointerEventRaised -= HandleSnappedObjectPointerEvent;

            // isKinematic は SDK の Grabbable に管理を委ねる（自前で操作しない）

            _snappedGrabbable = null;
            _snappedObjectType = null;

            // 接続状態の変化を通知
            SnapZoneManager.Instance?.NotifyConnectionChanged();

            Debug.LogFormat("[SimpleSnapZone] {0}: オブジェクトを解除しました。", gameObject.name);
        }

        // --- プライベートメソッド ---

        /// <summary>
        /// スナップ済みオブジェクトが再度掴まれた時の処理
        /// </summary>
        private void HandleSnappedObjectPointerEvent(PointerEvent evt)
        {
            if (evt.Type == PointerEventType.Select)
            {
                // オブジェクトが掴まれた = スナップ解除
                // イベント解除を先に行い、SnapObjectType.HandlePointerEvent との競合を防ぐ
                if (_snappedGrabbable != null)
                {
                    _snappedGrabbable.WhenPointerEventRaised -= HandleSnappedObjectPointerEvent;
                }

                var previousGrabbable = _snappedGrabbable;
                _snappedGrabbable = null;
                _snappedObjectType = null;

                // 接続状態の変化を通知
                SnapZoneManager.Instance?.NotifyConnectionChanged();

                Debug.LogFormat("[SimpleSnapZone] {0}: オブジェクトがGrabされたためスナップ解除。", gameObject.name);
            }
        }

        /// <summary>
        /// オフセットを加味した最終的なスナップ位置と回転を計算する
        /// </summary>
        private void GetTargetPosAndRot(EquipmentType type, out Vector3 pos, out Quaternion rot)
        {
            Transform target = GetSnapTargetForType(type);
            SnapConfig config = allowedObjects.Find(c => c.allowedType == type);
            
            if (target != null)
            {
                pos = target.position;
                rot = target.rotation;
                if (config != null)
                {
                    // ターゲットのローカル空間におけるオフセットを加算
                    pos += target.TransformDirection(config.positionOffset);
                    rot *= Quaternion.Euler(config.rotationOffset);
                }
            }
            else
            {
                pos = Vector3.zero;
                rot = Quaternion.identity;
            }
        }

        /// <summary>
        /// スナップアニメーション
        /// </summary>
        private IEnumerator MoveToSnapTarget(EquipmentType type)
        {
            _isSnapping = true;
            yield return new WaitForFixedUpdate();

            // 修正済みメソッドを使って正しいターゲットを取得（オフセット加味）
            GetTargetPosAndRot(type, out Vector3 targetPos, out Quaternion targetRot);

            // SDK の Grabbable が kinematic を管理するため、速度のみリセット
            Rigidbody rb = _snappedGrabbable.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            float elapsedTime = 0;
            Vector3 startPos = _snappedGrabbable.transform.position;
            Quaternion startRot = _snappedGrabbable.transform.rotation;

            while (elapsedTime < snapDuration)
            {
                // スナップ中に再度掴まれた場合は中断
                if (_snappedGrabbable == null || _snappedGrabbable.SelectingPointsCount > 0)
                {
                    _isSnapping = false;
                    yield break;
                }

                float t = elapsedTime / snapDuration;
                t = t * t * (3f - 2f * t); // Smoothstep

                _snappedGrabbable.transform.position = Vector3.Lerp(startPos, targetPos, t);
                _snappedGrabbable.transform.rotation = Quaternion.Lerp(startRot, targetRot, t);

                elapsedTime += Time.deltaTime;
                yield return null;
            }

            // 親子関係を変更せず、ワールド座標で位置を固定
            // LateUpdate で SnapTarget に追従するため SetParent は不要
            _snappedGrabbable.transform.position = targetPos;
            _snappedGrabbable.transform.rotation = targetRot;

            _isSnapping = false;

            // 接続状態の変化を通知
            SnapZoneManager.Instance?.NotifyConnectionChanged();

            Debug.LogFormat("[SimpleSnapZone] {0}: オブジェクトをスナップしました。", gameObject.name);
        }

        /// <summary>
        /// スナップ中のオブジェクトを SnapTarget の位置に追従させる。
        /// SetParent を使わない方式のため、デバイス移動時にも正しい位置を維持する。
        /// </summary>
        private void LateUpdate()
        {
            // スナップ中で、掴まれていない、かつアニメーション中でない場合のみ追従
            if (_snappedGrabbable != null && !_isSnapping
                && _snappedGrabbable.SelectingPointsCount == 0
                && _snappedObjectType != null)
            {
                GetTargetPosAndRot(_snappedObjectType.objectType, out Vector3 targetPos, out Quaternion targetRot);
                _snappedGrabbable.transform.position = targetPos;
                _snappedGrabbable.transform.rotation = targetRot;
            }
        }
    }
}
