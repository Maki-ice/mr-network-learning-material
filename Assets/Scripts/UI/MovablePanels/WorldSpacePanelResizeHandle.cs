using UnityEngine;
using UnityEngine.EventSystems;

namespace TryAR.UI.MovablePanels
{
    [DisallowMultipleComponent]
    public sealed class WorldSpacePanelResizeHandle : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private RectTransform _targetRect;
        [SerializeField] private Vector2 _minimumSize = new Vector2(320f, 220f);
        [SerializeField] private Vector2 _maximumSize = new Vector2(900f, 640f);
        [SerializeField] private float _screenDeltaScale = 1f;

        private Vector2 _startPointer;
        private Vector2 _startSize;
        private bool _isDragging;

        public void SetTarget(RectTransform targetRect)
        {
            _targetRect = targetRect;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_targetRect == null)
            {
                Canvas parentCanvas = GetComponentInParent<Canvas>();
                if (parentCanvas != null)
                {
                    _targetRect = parentCanvas.GetComponent<RectTransform>();
                }
            }

            if (_targetRect == null)
            {
                _isDragging = false;
                return;
            }

            _startPointer = eventData.position;
            _startSize = _targetRect.sizeDelta;
            _isDragging = true;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_isDragging || _targetRect == null)
            {
                return;
            }

            Vector2 delta = (eventData.position - _startPointer) * _screenDeltaScale;
            Vector2 nextSize = new Vector2(
                Mathf.Clamp(_startSize.x + delta.x, _minimumSize.x, _maximumSize.x),
                Mathf.Clamp(_startSize.y - delta.y, _minimumSize.y, _maximumSize.y));

            _targetRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, nextSize.x);
            _targetRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, nextSize.y);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            _isDragging = false;
        }
    }
}
