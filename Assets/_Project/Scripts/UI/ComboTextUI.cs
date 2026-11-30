using TMPro;
using System.Collections;
using DunyaMutfagi.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DunyaMutfagi.UI
{
    /// <summary>
    /// Zincirleme patlamalarda ve güçlendirici birleşimlerinde tahtanın üstünde "Güzel!", "Harika!" gibi
    /// övgü yazısı gösterir. Yazı büyüyerek çıkar, kısa bekler, yükselerek söner.
    /// </summary>
    public class ComboTextUI : MonoBehaviour
    {
        [SerializeField] BoardController board;
        [SerializeField] TMP_Text label;

        [Tooltip("Zincirin kaçıncı dalgasında hangi yazı çıkar: [0] = 2. dalga, [1] = 3. dalga... " +
                 "Zincir daha uzunsa son yazı kullanılır. İlk dalga (normal eşleşme) yazı göstermez.")]
        [SerializeField] string[] cascadeWords = { "Güzel!", "Harika!", "Muhteşem!", "Şef İşi!" };
        [SerializeField] Color[] cascadeColors =
        {
            new Color(1f, 0.85f, 0.3f), new Color(1f, 0.6f, 0.2f), new Color(1f, 0.4f, 0.35f), new Color(0.75f, 0.45f, 1f),
        };

        [Tooltip("İki güçlendirici ya da Şapka birleştirildiğinde gösterilen yazı.")]
        [SerializeField] string comboWord = "Süper Kombo!";
        [SerializeField] Color comboColor = new Color(0.4f, 0.85f, 1f);

        [Header("Zamanlama (sn)")]
        [SerializeField] float popTime = 0.25f;
        [SerializeField] float holdTime = 0.45f;
        [SerializeField] float fadeTime = 0.35f;
        [Tooltip("Sönerken yukarı kayma (piksel).")]
        [SerializeField] float rise = 60f;

        RectTransform rect;
        Vector2 basePos;
        int shownLevel = -1;

        void Awake()
        {
            rect = label.rectTransform;
            basePos = rect.anchoredPosition;
            label.gameObject.SetActive(false);
        }

        void OnEnable()
        {
            board.SwapStarted += OnSwap;
            board.CellsCleared += OnCleared;
            board.ComboTriggered += OnCombo;
        }

        void OnDisable()
        {
            board.SwapStarted -= OnSwap;
            board.CellsCleared -= OnCleared;
            board.ComboTriggered -= OnCombo;
        }

        void OnSwap() => shownLevel = -1;

        void OnCleared(int step)
        {
            if (step < 1 || cascadeWords.Length == 0) return;
            int i = Mathf.Min(step - 1, cascadeWords.Length - 1);
            if (i <= shownLevel) return; // aynı yazıyı tekrarlama, yalnızca yükselt
            shownLevel = i;
            Show(cascadeWords[i], cascadeColors.Length > 0 ? cascadeColors[Mathf.Min(i, cascadeColors.Length - 1)] : Color.white);
        }

        void OnCombo(Vector2Int _) => Show(comboWord, comboColor);

        void Show(string text, Color color)
        {
            StopAllCoroutines();
            StartCoroutine(Play(text, color));
        }

        IEnumerator Play(string text, Color color)
        {
            label.text = text;
            label.gameObject.SetActive(true);
            rect.anchoredPosition = basePos;

            for (float t = 0f; t < popTime; t += Time.deltaTime)
            {
                float k = UiTween.EaseOutBack(Mathf.Clamp01(t / popTime), 2.5f);
                rect.localScale = Vector3.one * Mathf.Max(0f, k);
                label.color = new Color(color.r, color.g, color.b, Mathf.Clamp01(t / (popTime * 0.5f)));
                yield return null;
            }
            rect.localScale = Vector3.one;
            label.color = color;

            yield return new WaitForSeconds(holdTime);

            for (float t = 0f; t < fadeTime; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / fadeTime);
                rect.anchoredPosition = basePos + Vector2.up * rise * UiTween.EaseOutQuad(k);
                label.color = new Color(color.r, color.g, color.b, 1f - k);
                yield return null;
            }
            label.gameObject.SetActive(false);
        }
    }
}
