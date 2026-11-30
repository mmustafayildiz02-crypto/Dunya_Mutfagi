using UnityEngine;

namespace DunyaMutfagi.UI
{
    /// <summary>
    /// Bu RectTransform'u cihazın güvenli alanına (Screen.safeArea) oturtur; çentik ve
    /// yuvarlak köşelerin altında kalmaması gereken UI (üst bar, alt menü) bunun içine konur.
    /// Tam ekran olması gereken karartma katmanları bunun dışında kalmalıdır.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
#if UNITY_EDITOR
        /// <summary>Yalnızca editör testleri için: çentikli bir ekranı taklit eder (piksel cinsinden güvenli alan).</summary>
        public static Rect? EditorOverride;
        static Rect CurrentSafeArea => EditorOverride ?? Screen.safeArea;
#else
        static Rect CurrentSafeArea => Screen.safeArea;
#endif

        Rect lastSafeArea;
        Vector2Int lastScreenSize;

        void OnEnable() => Apply();

        void Update()
        {
            if (CurrentSafeArea != lastSafeArea || lastScreenSize.x != Screen.width || lastScreenSize.y != Screen.height)
                Apply();
        }

        void Apply()
        {
            lastSafeArea = CurrentSafeArea;
            lastScreenSize = new Vector2Int(Screen.width, Screen.height);
            if (Screen.width <= 0 || Screen.height <= 0) return;

            var rt = (RectTransform)transform;
            Vector2 min = lastSafeArea.position;
            Vector2 max = lastSafeArea.position + lastSafeArea.size;
            rt.anchorMin = new Vector2(min.x / Screen.width, min.y / Screen.height);
            rt.anchorMax = new Vector2(max.x / Screen.width, max.y / Screen.height);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
