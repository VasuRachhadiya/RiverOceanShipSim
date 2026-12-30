using UnityEngine;

namespace ShipSim.Core
{
    /// <summary>
    /// Keeps native-DPI mobile HUD panels inside device safe areas (notches, rounded corners,
    /// Dynamic Island, home indicators) across orientation changes.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    [ExecuteAlways]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        [SerializeField] private bool applyLeft = true;
        [SerializeField] private bool applyRight = true;
        [SerializeField] private bool applyTop = true;
        [SerializeField] private bool applyBottom = true;

        private RectTransform _rectTransform;
        private Rect _lastSafeArea;
        private Vector2Int _lastScreenSize;
        private ScreenOrientation _lastOrientation;

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            ApplyIfChanged(force: true);
        }

        private void Update()
        {
            ApplyIfChanged(force: false);
        }

        private void ApplyIfChanged(bool force)
        {
            if (_rectTransform == null)
            {
                _rectTransform = GetComponent<RectTransform>();
                if (_rectTransform == null) return;
            }

            var safe = Screen.safeArea;
            var screenSize = new Vector2Int(Screen.width, Screen.height);
            var orientation = Screen.orientation;

            if (!force && safe == _lastSafeArea && screenSize == _lastScreenSize && orientation == _lastOrientation)
            {
                return;
            }

            if (screenSize.x <= 0 || screenSize.y <= 0)
            {
                return;
            }

            _lastSafeArea = safe;
            _lastScreenSize = screenSize;
            _lastOrientation = orientation;

            Vector2 anchorMin = safe.position;
            Vector2 anchorMax = safe.position + safe.size;

            anchorMin.x = applyLeft ? anchorMin.x / screenSize.x : 0f;
            anchorMin.y = applyBottom ? anchorMin.y / screenSize.y : 0f;
            anchorMax.x = applyRight ? anchorMax.x / screenSize.x : 1f;
            anchorMax.y = applyTop ? anchorMax.y / screenSize.y : 1f;

            _rectTransform.anchorMin = anchorMin;
            _rectTransform.anchorMax = anchorMax;
            _rectTransform.offsetMin = Vector2.zero;
            _rectTransform.offsetMax = Vector2.zero;
        }
    }
}
