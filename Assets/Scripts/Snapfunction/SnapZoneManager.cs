using UnityEngine;
using System;
using System.Collections.Generic;
using Oculus.Interaction;

namespace TryAR.Snap
{
    /// <summary>
    /// シーン全体のSnapZoneを管理し、掴んでいるオブジェクトに対して
    /// 最も近い有効なSnapZoneのみゴーストを表示するマネージャー
    /// (距離ベース判定版: Collider Triggerに依存しない)
    /// </summary>
    public class SnapZoneManager : MonoBehaviour
    {
        public static SnapZoneManager Instance { get; private set; }

        /// <summary>
        /// 接続状態が変化した時に発火するイベント（スナップ完了/解除時）
        /// </summary>
        public static event Action OnConnectionChanged;

        [Header("Settings")]
        [Tooltip("SnapZoneの更新間隔（秒）")]
        public float updateInterval = 0.05f;

        [Tooltip("スナップ判定の最大半径（メートル）。この範囲内で最も近いポートにゴーストを表示し、手を離すとスナップする。")]
        public float maxSnapRadius = 0.04f; // 0.07fから0.04f（4cm）に変更し誤スナップを防止

        // シーン内の全SnapZoneのリスト
        private List<SimpleSnapZone> _allSnapZones = new List<SimpleSnapZone>();

        // 現在掴んでいるオブジェクトたち (複数ハンド対応のためHashSet)
        private HashSet<SnapObjectType> _grabbedObjects = new HashSet<SnapObjectType>();

        // 各オブジェクトごとの現在アクティブな（ゴースト表示中の）ゾーン
        private Dictionary<SnapObjectType, SimpleSnapZone> _activeZones = new Dictionary<SnapObjectType, SimpleSnapZone>();

        private float _lastUpdateTime;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            Debug.Log("[SnapZoneManager] Start: Collecting any unregistered SimpleSnapZones...");
            SimpleSnapZone[] zones = FindObjectsByType<SimpleSnapZone>(FindObjectsSortMode.None);
            int collectedCount = 0;
            foreach (var zone in zones)
            {
                if (!_allSnapZones.Contains(zone))
                {
                    _allSnapZones.Add(zone);
                    collectedCount++;
                }
            }
            Debug.LogFormat("[SnapZoneManager] Start: Completed. Registered {0} via OnEnable, collected {1} via fallback. Total: {2}", 
                _allSnapZones.Count - collectedCount, collectedCount, _allSnapZones.Count);
        }

        private void Update()
        {
            if (_grabbedObjects.Count == 0) return;

            if (Time.time - _lastUpdateTime < updateInterval) return;
            _lastUpdateTime = Time.time;

            foreach (var obj in _grabbedObjects)
            {
                UpdateNearestZoneForObject(obj);
            }
        }

        // --- SnapZone 登録 / 解除 ---

        /// <summary>
        /// SnapZoneをマネージャーに登録する（SimpleSnapZone.OnEnable から呼ばれる）
        /// </summary>
        public void RegisterSnapZone(SimpleSnapZone zone)
        {
            if (zone != null && !_allSnapZones.Contains(zone))
            {
                _allSnapZones.Add(zone);
                Debug.LogFormat("[SnapZoneManager] RegisterSnapZone: {0} (total: {1})", zone.gameObject.name, _allSnapZones.Count);
            }
        }

        /// <summary>
        /// SnapZoneをマネージャーから解除する（SimpleSnapZone.OnDisable から呼ばれる）
        /// </summary>
        public void UnregisterSnapZone(SimpleSnapZone zone)
        {
            if (zone != null && _allSnapZones.Remove(zone))
            {
                Debug.LogFormat("[SnapZoneManager] UnregisterSnapZone: {0} (total: {1})", zone.gameObject.name, _allSnapZones.Count);
            }

            // activeZoneからも消す
            var keysToUpdate = new List<SnapObjectType>();
            foreach (var kvp in _activeZones)
            {
                if (kvp.Value == zone)
                {
                    keysToUpdate.Add(kvp.Key);
                }
            }
            foreach (var key in keysToUpdate)
            {
                _activeZones[key] = null;
            }
        }

        // --- Grabbable Event Handlers ---

        public void OnObjectGrabbed(SnapObjectType obj)
        {
            Debug.LogFormat("[SnapZoneManager] OnObjectGrabbed: {0}", obj.gameObject.name);
            if (!_grabbedObjects.Contains(obj))
            {
                _grabbedObjects.Add(obj);
                _activeZones[obj] = null;
            }
        }

        public void OnObjectReleased(SnapObjectType obj)
        {
            Debug.LogFormat("[SnapZoneManager] OnObjectReleased: {0}", obj.gameObject.name);
            if (_grabbedObjects.Contains(obj))
            {
                bool didSnap = false;

                // --- 距離ベース: リリース時に最終的な最近傍ゾーンを再計算 ---
                SimpleSnapZone bestZone = FindNearestValidZone(obj);

                if (bestZone != null)
                {
                    if (!bestZone.IsOccupied && bestZone.gameObject.activeInHierarchy)
                    {
                        Debug.LogFormat("[SnapZoneManager] Triggering Snap to {0}", bestZone.gameObject.name);
                        bestZone.TrySnapObject(obj);
                        didSnap = true;
                    }
                    else
                    {
                        Debug.LogWarningFormat(
                            "[SnapZoneManager] Cannot Snap to {0}: IsOccupied={1}, activeInHierarchy={2}",
                            bestZone.gameObject.name,
                            bestZone.IsOccupied,
                            bestZone.gameObject.activeInHierarchy);
                    }
                }
                else
                {
                    Debug.LogFormat("[SnapZoneManager] No trigger-overlapped zone for {0} to snap.", obj.gameObject.name);
                }

                // クリーンアップ
                if (_activeZones.ContainsKey(obj) && _activeZones[obj] != null)
                {
                    _activeZones[obj].HideGhost();
                }

                _grabbedObjects.Remove(obj);
                _activeZones.Remove(obj);
                
                // 接続状態が変化したことを通知
                if (didSnap)
                {
                    OnConnectionChanged?.Invoke();
                }
            }
        }

        // --- 距離ベース近傍探索ロジック ---

        /// <summary>
        /// 全SnapZoneの中から、指定オブジェクトに最も近い有効なゾーンを返す。
        /// BoxCollider の Trigger 内にない場合は null を返す。
        /// </summary>
        private SimpleSnapZone FindNearestValidZone(SnapObjectType obj)
        {
            SimpleSnapZone nearestZone = null;
            float nearestDistance = float.PositiveInfinity;
            Vector3 objPos = obj.transform.position;

            for (int i = 0; i < _allSnapZones.Count; i++)
            {
                SimpleSnapZone zone = _allSnapZones[i];
                if (zone == null || !zone.gameObject.activeInHierarchy || zone.IsOccupied) continue;
                if (!zone.CanAcceptType(obj.objectType)) continue;
                Transform target = zone.GetSnapTargetForType(obj.objectType);
                if (target == null) continue;

                float dist = Vector3.Distance(objPos, target.position);
                bool isTriggerOverlapped = zone.ContainsObject(obj);
                bool isWithinSnapRadius = maxSnapRadius > 0f && dist <= maxSnapRadius;
                if (!isTriggerOverlapped && !isWithinSnapRadius) continue;

                if (dist < nearestDistance)
                {
                    nearestDistance = dist;
                    nearestZone = zone;
                }
            }

            return nearestZone;
        }

        /// <summary>
        /// Grab中のオブジェクトに対して、最も近いゾーンのゴーストを表示する（距離ベース版）
        /// </summary>
        private void UpdateNearestZoneForObject(SnapObjectType obj)
        {
            SimpleSnapZone nearestZone = FindNearestValidZone(obj);

            // アクティブゾーンの更新
            SimpleSnapZone currentActive = _activeZones.ContainsKey(obj) ? _activeZones[obj] : null;

            if (nearestZone != currentActive)
            {
                if (currentActive != null) currentActive.HideGhost();
                
                if (nearestZone != null)
                {
                    nearestZone.ShowGhostForType(obj.objectType);
                }

                _activeZones[obj] = nearestZone;
            }
        }

        /// <summary>
        /// 接続状態の変化を外部から通知する（SimpleSnapZoneから呼ばれる）
        /// </summary>
        public void NotifyConnectionChanged()
        {
            OnConnectionChanged?.Invoke();
        }
    }
}
