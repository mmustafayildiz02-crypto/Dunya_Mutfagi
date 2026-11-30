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
        [SerializeField] Text label;
        [SerializeField] Text detail;
        [SerializeField] GameObject lockMark;
        [Tooltip("Açık satırlarda görünen ok (kilitliyse gizlenir).")]
        [SerializeField] GameObject arrow;
        [SerializeField] CanvasGroup group;

        public void Setup(string title, string subtitle, Color color, bool locked, Action onClick)
        {
            label.text = title;
            detail.text = subtitle;
            swatch.color = color;
            if (lockMark != null) lockMark.SetActive(locked);
            if (arrow != null) arrow.SetActive(!locked);
            if (group != null) group.alpha = locked ? 0.6f : 1f;
            button.interactable = !locked;
            button.onClick.RemoveAllListeners();
            if (!locked && onClick != null) button.onClick.AddListener(() => onClick());
        }
    }
}
