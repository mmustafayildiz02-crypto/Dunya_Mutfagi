using System.Collections;
using UnityEngine;

namespace DunyaMutfagi.UI
{
    /// <summary>Arayüz canlandırmaları için küçük yardımcılar (paket gerektirmez).</summary>
    public static class UiTween
    {
        /// <summary>Hedefi biraz aşıp geri oturan yumuşatma (0→1).</summary>
        public static float EaseOutBack(float t, float overshoot = 1.70158f)
        {
            t -= 1f;
            return 1f + t * t * ((overshoot + 1f) * t + overshoot);
        }

        public static float EaseOutQuad(float t) => 1f - (1f - t) * (1f - t);

        /// <summary>
        /// Ölçeği kısa bir an büyütüp <paramref name="baseScale"/>'e geri getirir (zıplama).
        /// <paramref name="unscaled"/> açıksa oyun duraklatılmışken de çalışır.
        /// </summary>
        public static IEnumerator Punch(Transform target, Vector3 baseScale, float amount, float duration, bool unscaled = false)
        {
            float t = 0f;
            while (t < duration)
            {
                t += unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
                float k = Mathf.Clamp01(t / duration);
                // 0'dan tepeye hızlı çık, sönümlenerek dön
                float wave = Mathf.Sin(k * Mathf.PI) * (1f - k * 0.5f);
                target.localScale = baseScale * (1f + amount * wave);
                yield return null;
            }
            target.localScale = baseScale;
        }
    }
}
