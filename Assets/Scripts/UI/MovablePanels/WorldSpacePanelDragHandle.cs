using UnityEngine;
using UnityEngine.EventSystems;

namespace TryAR.UI.MovablePanels
{
    [DisallowMultipleComponent]
    public sealed class WorldSpacePanelDragHandle : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private Transform _target;
        [SerializeField] private Camera _eventCamera;

        private Plane _dragPlane;
        private Vector3 _worldOffset;
        private bool _isDragging;

        public void SetTarget(Transform target)
        {
            _target = target;
        }

        public void SetEventCamera(Camera eventCamera)
        {
            _eventCamera = eventCamera;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_target == null)
            {
                _target = transform.root;
            }

            Camera camera = ResolveCamera(eventData);
            if (_target == null || camera == null)
            {
                _isDragging = false;
                return;
            }

            _dragPlane = new Plane(_target.forward, _target.position);
            _isDragging = TryGetWorldPoint(eventData.position, camera, out Vector3 hitPoint);
            _worldOffset = _isDragging ? _target.position - hitPoint : Vector3.zero;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_isDragging || _target == null)
            {
                return;
            }

            Camera camera = ResolveCamera(eventData);
            if (camera != null && TryGetWorldPoint(eventData.position, camera, out Vector3 hitPoint))
            {
                _target.position = hitPoint + _worldOffset;
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            _isDragging = false;
        }

        private Camera ResolveCamera(PointerEventData eventData)
        {
            return eventData.pressEventCamera
                ?? eventData.enterEventCamera
                ?? _eventCamera
                ?? Camera.main;
        }

        private bool TryGetWorldPoint(Vector2 screenPosition, Camera camera, out Vector3 point)
        {
            Ray ray = camera.ScreenPointToRay(screenPosition);
            if (_dragPlane.Raycast(ray, out float enter))
            {
                point = ray.GetPoint(enter);
                return true;
            }

            point = default;
            return false;
        }
    }
}
