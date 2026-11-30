using TMPro;
using System;
using UnityEngine;
using UnityEngine.UI;

namespace DunyaMutfagi.Menu
{
    /// <summary>Ülke / yemek listesindeki tek satır: renk işareti, ad, alt bilgi, kilit durumu.</summary>
    public class MenuListItemUI : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] Image swatch;
        [SerializeField] TMP_Text label;
        [SerializeField] TMP_Text detail;
        [SerializeField] GameObject lockMark;
        [Tooltip("Açık satırlarda görünen ok (kilitliyse gizlenir).")]
        [SerializeField] GameObject arrow;
        [SerializeField] CanvasGroup group;

        [Header("Kilitli satır")]
        [Tooltip("Kilitli satırda ad ve alt bilgi rengi. Satır saydamlaştırılmaz; yazı koyu pasaport zemininde de okunur kalır.")]
        [SerializeField] Color lockedLabelColor = new Color(0.33f, 0.27f, 0.24f);
        [SerializeField] Color lockedDetailColor = new Color(0.42f, 0.33f, 0.28f);
        [Tooltip("Kilitli satırda renk işaretinin griye karışma oranı.")]
        [SerializeField, Range(0f, 1f)] float lockedSwatchDesaturate = 0.65f;
        [Tooltip("Kilitli satırın arka planı (butonun pasif rengi). Opak olmalı; yarı saydam olursa koyu zemin içinden görünür.")]
        [SerializeField] Color lockedBackground = new Color(0.86f, 0.83f, 0.80f, 1f);

        Color labelColor, detailColor;
        bool colorsCached;

        public void Setup(string title, string subtitle, Color color, bool locked, Action onClick)
        {
            if (!colorsCached) { labelColor = label.color; detailColor = detail.color; colorsCached = true; }
            label.text = title;
            detail.text = subtitle;
            label.color = locked ? lockedLabelColor : labelColor;
            detail.color = locked ? lockedDetailColor : detailColor;
            float grey = color.grayscale;
            swatch.color = locked ? Color.Lerp(color, new Color(grey, grey, grey), lockedSwatchDesaturate) : color;
            if (lockMark != null) lockMark.SetActive(locked);
            if (arrow != null) arrow.SetActive(!locked);
            if (group != null) group.alpha = 1f;
            var colors = button.colors;
            colors.disabledColor = lockedBackground;
            button.colors = colors;
            button.interactable = !locked;
            button.onClick.RemoveAllListeners();
            if (!locked && onClick != null) button.onClick.AddListener(() => onClick());
        }
    }
}
