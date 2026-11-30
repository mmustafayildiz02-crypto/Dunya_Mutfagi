using System.Collections;
using UnityEngine;

namespace DunyaMutfagi.UI
{
    /// <summary>
    /// Panel (kart) her açıldığında küçükten büyüyerek ve belirerek gelir.
    /// Oyun duraklatılmışken de çalışır (unscaled time).
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class PanelPop : MonoBehaviour
    {
        [SerializeField] float duration = 0.28f;
        [SerializeField, Range(0.3f, 1f)] float startScale = 0.75f;

        CanvasGroup group;
        Vector3 baseScale;

        void Awake()
        {
            group = GetComponent<CanvasGroup>();
            baseScale = transform.localScale;
        }

        void OnEnable() => StartCoroutine(Play());

        void OnDisable()
        {
            transform.localScale = baseScale;
            group.alpha = 1f;
        }

        IEnumerator Play()
        {
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.Clamp01(t / duration);
                transform.localScale = baseScale * Mathf.LerpUnclamped(startScale, 1f, UiTween.EaseOutBack(k));
                group.alpha = Mathf.Clamp01(k * 2f);
                yield return null;
            }
            transform.localScale = baseScale;
            group.alpha = 1f;
        }
    }
}
