using UnityEngine;

namespace TryAR.ExerciseManage
{
    [RequireComponent(typeof(CanvasGroup))]
    public class UIPanelVisibilityController : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private bool _disableGameObjectWhenHidden = true;
        [SerializeField] private bool _visibleOnStart = true;

        private bool _visibilityWasSet;

        private void Awake()
        {
            ResolveCanvasGroup();
        }

        private void Start()
        {
            if (!_visibilityWasSet)
            {
                SetVisible(_visibleOnStart);
            }
        }

        public void Show()
        {
            SetVisible(true);
        }

        public void Hide()
        {
            SetVisible(false);
        }

        public void SetVisible(bool visible)
        {
            _visibilityWasSet = true;
            ResolveCanvasGroup();

            if (visible && !gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }

            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = visible ? 1f : 0f;
                _canvasGroup.interactable = visible;
                _canvasGroup.blocksRaycasts = visible;
            }

            if (!visible && _disableGameObjectWhenHidden)
            {
                gameObject.SetActive(false);
            }
        }

        private void ResolveCanvasGroup()
        {
            if (_canvasGroup != null)
            {
                return;
            }

            _canvasGroup = GetComponent<CanvasGroup>();
        }
    }
}
