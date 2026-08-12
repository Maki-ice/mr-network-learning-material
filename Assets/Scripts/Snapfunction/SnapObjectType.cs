// SnapObjectType.cs
using UnityEngine;
using Oculus.Interaction;

namespace TryAR.Snap
{
    /// <summary>
    /// スナップ可能なオブジェクトの種類を定義するEnum
    /// </summary>
    public enum EquipmentType
    {
        None,           // 設定なし
        Router,         // ルーター
        Switch,         // スイッチ
        PC,             // パソコン
        Cable,          // ケーブル
        Server,         // サーバー
        OpticalFiber,   // 光ファイバー
        LAN,            // LANケーブル
        ONU,            // ONU
        SC              // SC
    }

    /// <summary>
    /// スナップ可能なオブジェクトにアタッチするコンポーネント
    /// Grabbableと連携してSnapZoneManagerに掴み/離しを通知する
    /// </summary>
    public class SnapObjectType : MonoBehaviour
    {
        [Tooltip("このオブジェクトの種類を選択してください")]
        public EquipmentType objectType;

        private Grabbable _grabbable;

        private void Awake()
        {
            _grabbable = GetComponent<Grabbable>();
        }

        private void OnEnable()
        {
            if (_grabbable != null)
            {
                _grabbable.WhenPointerEventRaised += HandlePointerEvent;
            }
        }

        private void OnDisable()
        {
            if (_grabbable != null)
            {
                _grabbable.WhenPointerEventRaised -= HandlePointerEvent;
            }
        }

        /// <summary>
        /// Grabbableのポインターイベントをハンドリング
        /// </summary>
        private void HandlePointerEvent(PointerEvent evt)
        {
            if (SnapZoneManager.Instance == null) return;

            if (evt.Type == PointerEventType.Select)
            {
                // オブジェクトが掴まれた
                Debug.Log($"[SnapObjectType] {gameObject.name}: Grabbed (Select)");
                SnapZoneManager.Instance.OnObjectGrabbed(this);
            }
            else if (evt.Type == PointerEventType.Unselect)
            {
                // オブジェクトが離された
                Debug.Log($"[SnapObjectType] {gameObject.name}: Released (Unselect)");
                SnapZoneManager.Instance.OnObjectReleased(this);
            }
        }
    }
}