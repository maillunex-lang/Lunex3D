using UnityEngine;
using UnityEngine.UI;

namespace Lunex.AL05
{
    public sealed class HudLayout : MonoBehaviour
    {
        [SerializeField] Canvas canvas;
        [SerializeField] RectTransform safeRoot;
        public Rect SafeRect { get; private set; }
        public int ScreenWidth { get; private set; }
        public int ScreenHeight { get; private set; }
        public float Scale { get; private set; } = 1;
        public Canvas Canvas => canvas;
        public RectTransform SafeRoot => safeRoot;

        public void Bind(Canvas overlay, RectTransform root)
        {
            canvas = overlay;
            safeRoot = root;
            Refresh();
        }

        public bool Refresh() => Apply(Screen.width, Screen.height, Screen.safeArea);

        public bool Apply(int width, int height, Rect safe)
        {
            float scale = Mathf.Min(safe.width / 2240f, safe.height / 1260f);
            if (scale <= 0 || (width == ScreenWidth && height == ScreenHeight && safe == SafeRect && Mathf.Approximately(Scale, scale) &&
                Mathf.Approximately(safeRoot.rect.width, safe.width / scale))) return false;
            ScreenWidth = width;
            ScreenHeight = height;
            SafeRect = safe;
            Scale = scale;
            canvas.scaleFactor = Scale;
            safeRoot.anchorMin = safeRoot.anchorMax = Vector2.zero;
            safeRoot.pivot = Vector2.zero;
            safeRoot.anchoredPosition = safe.position / Scale;
            safeRoot.sizeDelta = safe.size / Scale;
            return true;
        }

        public static Rect JoyZone(Rect safe, float scale) =>
            new Rect(safe.position + Vector2.one * (32 * scale), new Vector2(420, 380) * scale);
    }
}
