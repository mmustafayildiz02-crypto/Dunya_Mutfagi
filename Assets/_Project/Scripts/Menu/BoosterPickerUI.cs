using TMPro;
using System.Collections.Generic;
using DunyaMutfagi.Core;
using DunyaMutfagi.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace DunyaMutfagi.Menu
{
    /// <summary>
    /// Bilgi Kartı'ndaki başlangıç güçlendiricisi seçimi (GDD 6): Bıçak / Tencere / Şapka.
    /// Seçimler OYNA'ya basılınca ücretlendirilir.
    /// </summary>
    public class BoosterPickerUI : MonoBehaviour
    {
        [System.Serializable]
        public class Option
        {
            public SpecialKind kind;
            public string label;
            public Button button;
            public TMP_Text text;
            public Image background;
        }

        [SerializeField] List<Option> options = new List<Option>();
        [SerializeField] TMP_Text totalText;
        [SerializeField] Color normalColor = Color.white;
        [SerializeField] Color selectedColor = new Color(0.95f, 0.76f, 0.3f);

        readonly HashSet<SpecialKind> selected = new HashSet<SpecialKind>();

        public int TotalCost
        {
            get
            {
                int total = 0;
                foreach (var k in selected) total += PriceOf(k);
                return total;
            }
        }

        public IEnumerable<SpecialKind> Selected => selected;

        void Awake()
        {
            foreach (var o in options)
            {
                var opt = o;
                opt.button.onClick.AddListener(() => Toggle(opt.kind));
            }
        }

        void OnEnable() => PlayerProgress.Changed += Refresh;
        void OnDisable() => PlayerProgress.Changed -= Refresh;

        public static int PriceOf(SpecialKind kind)
        {
            var c = PlayerProgress.Config;
            switch (kind)
            {
                case SpecialKind.KnifeHorizontal:
                case SpecialKind.KnifeVertical: return c.knifeBoosterPrice;
                case SpecialKind.Pot: return c.potBoosterPrice;
                case SpecialKind.Hat: return c.hatBoosterPrice;
                default: return 0;
            }
        }

        public void ResetSelection()
        {
            selected.Clear();
            Refresh();
        }

        void Toggle(SpecialKind kind)
        {
            if (!selected.Remove(kind))
            {
                if (!PlayerProgress.CanAfford(TotalCost + PriceOf(kind))) return;
                selected.Add(kind);
            }
            Refresh();
        }

        /// <summary>Seçilenlerin ücretini öder. Yetersizse false.</summary>
        public bool TryPurchase() => TotalCost == 0 || PlayerProgress.TrySpend(TotalCost);

        void Refresh()
        {
            int total = TotalCost;
            foreach (var o in options)
            {
                bool on = selected.Contains(o.kind);
                int price = PriceOf(o.kind);
                o.background.color = on ? selectedColor : normalColor;
                o.text.text = $"{o.label}\n{price} altın";
                o.button.interactable = on || PlayerProgress.CanAfford(total + price);
            }
            totalText.text = total > 0 ? $"Başlangıç güçlendiricisi: {total} altın" : "Başlangıç güçlendiricisi seç (isteğe bağlı)";
        }
    }
}
