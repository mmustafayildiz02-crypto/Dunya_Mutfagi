using DunyaMutfagi.Economy;
using UnityEngine;

namespace DunyaMutfagi.Core
{
    /// <summary>
    /// Güçlendiriciler ve birleşimlerde kamerayı kısa süre sarsar. Konumu sahiplenmez: BoardCameraFitter'ın
    /// verdiği konuma küçük bir sapma ekler. Ayarlardaki "Titreşim" kapalıysa sarsmaz.
    /// </summary>
    [DefaultExecutionOrder(100)] // BoardCameraFitter'dan sonra
    public class CameraShake : MonoBehaviour
    {
        [SerializeField] BoardController board;

        [Header("Şiddet (dünya birimi)")]
        [SerializeField] float knife = 0.06f;
        [SerializeField] float pot = 0.1f;
        [SerializeField] float hat = 0.16f;
        [SerializeField] float combo = 0.2f;

        [Tooltip("Sarsıntının sönme süresi (sn).")]
        [SerializeField] float duration = 0.3f;
        [Tooltip("Sarsıntı hızı (salınım/sn).")]
        [SerializeField] float frequency = 28f;

        float strength;
        float timeLeft;
        Vector3 basePos;
        Vector3 lastOffset;
        bool hasBase;

        void OnEnable()
        {
            board.SpecialActivated += OnSpecial;
            board.ComboTriggered += OnCombo;
        }

        void OnDisable()
        {
            board.SpecialActivated -= OnSpecial;
            board.ComboTriggered -= OnCombo;
            if (hasBase) transform.position = basePos;
            lastOffset = Vector3.zero;
            hasBase = false;
        }

        void OnSpecial(Vector2Int _, SpecialKind kind)
        {
            switch (kind)
            {
                case SpecialKind.KnifeHorizontal:
                case SpecialKind.KnifeVertical: Shake(knife); break;
                case SpecialKind.Pot: Shake(pot); break;
                case SpecialKind.Hat: Shake(hat); break;
            }
        }

        void OnCombo(Vector2Int _) => Shake(combo);

        /// <summary>Sarsıntı başlatır; devam eden daha güçlüyse onu korur.</summary>
        public void Shake(float amount)
        {
            if (!PlayerProgress.VibrationOn) return;
            float current = timeLeft > 0f ? strength * (timeLeft / duration) : 0f;
            if (amount < current) return;
            strength = amount;
            timeLeft = duration;
        }

        void LateUpdate()
        {
            // Fitter bu karede kamerayı yeniden konumladıysa yeni taban odur
            if (!hasBase || transform.position != basePos + lastOffset) basePos = transform.position;
            hasBase = true;

            Vector3 offset = Vector3.zero;
            if (timeLeft > 0f)
            {
                timeLeft -= Time.deltaTime;
                float k = Mathf.Clamp01(timeLeft / duration);
                float t = Time.time * frequency;
                offset = new Vector3(Mathf.PerlinNoise(t, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, t) - 0.5f, 0f)
                         * (2f * strength * k * k);
            }

            transform.position = basePos + offset;
            lastOffset = offset;
        }
    }
}
