using TMPro;
using DunyaMutfagi.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace DunyaMutfagi.Menu
{
    /// <summary>Basit mağaza (GDD 6): canları altınla doldurma. Gerçek parayla satın alma kapsam dışı.</summary>
    public class ShopPanelUI : MonoBehaviour
    {
        [SerializeField] GameObject root;
        [SerializeField] TMP_Text coinsText;
        [SerializeField] Button refillButton;
        [SerializeField] TMP_Text refillText;
        [SerializeField] Button closeButton;

        [SerializeField] string refillLabel = "CANLARI DOLDUR  ({0} altın)";
        [SerializeField] string fullLabel = "CANLAR DOLU";
        [SerializeField] string notEnoughLabel = "YETERSİZ ALTIN";

        void Awake()
        {
            refillButton.onClick.AddListener(() => PlayerProgress.TryBuyHeartRefill());
            closeButton.onClick.AddListener(Close);
        }

        void OnEnable() => PlayerProgress.Changed += Refresh;
        void OnDisable() => PlayerProgress.Changed -= Refresh;

        public bool IsOpen => root.activeSelf;

        public void Open()
        {
            root.SetActive(true);
            Refresh();
        }

        public void Close() => root.SetActive(false);

        void Refresh()
        {
            if (!root.activeSelf) return;
            coinsText.text = $"Altının: {PlayerProgress.Coins:N0}";
            int price = PlayerProgress.Config.heartRefillPrice;
            bool full = PlayerProgress.HeartsFull;
            bool afford = PlayerProgress.CanAfford(price);
            refillButton.interactable = !full && afford;
            refillText.text = full ? fullLabel : afford ? string.Format(refillLabel, price) : notEnoughLabel;
        }
    }
}
