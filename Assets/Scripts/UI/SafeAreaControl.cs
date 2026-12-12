using UnityEngine;
using Screen = UnityEngine.Device.Screen;

namespace SecondLife.UI
{
    // Nudge edge controls only as far as required by the current display cutouts.
    internal sealed class SafeAreaControl : MonoBehaviour
    {
        private RectTransform rect;
        private Vector2 original;
        private readonly Vector3[] corners = new Vector3[4];

        public static void Fit(RectTransform target)
        {
            if (!UnityEngine.Device.Application.isMobilePlatform) return;
            var fit = target.gameObject.AddComponent<SafeAreaControl>();
            fit.rect = target;
            fit.original = target.anchoredPosition;
        }

        private void LateUpdate()
        {
            var parent = (RectTransform)rect.parent;
            Rect safe = Screen.safeArea;
            // All game canvases render in screen-space overlay mode.
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, safe.min, null, out var min);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, safe.max, null, out var max);
            rect.GetLocalCorners(corners);
            Vector2 pivot = parent.InverseTransformPoint(rect.position);
            Vector2 origin = pivot - rect.anchoredPosition + original;
            Vector2 offset = Vector2.zero;
            if (rect.anchorMin.x == 0) offset.x = Mathf.Max(0, min.x + 8 - origin.x - corners[0].x);
            if (rect.anchorMax.x == 1) offset.x = Mathf.Min(0, max.x - 8 - origin.x - corners[2].x);
            if (rect.anchorMin.y == 0) offset.y = Mathf.Max(0, min.y + 8 - origin.y - corners[0].y);
            if (rect.anchorMax.y == 1) offset.y = Mathf.Min(0, max.y - 8 - origin.y - corners[2].y);
            if (rect.anchoredPosition != original + offset) rect.anchoredPosition = original + offset;
        }
    }
}
