using TMPro;
using DunyaMutfagi.Economy;
using DunyaMutfagi.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace DunyaMutfagi.UI
{
    /// <summary>Hamle bitince açılan teklif paneli (GDD 6): "+5 Hamle" altınla ya da Vazgeç.</summary>
    public class ExtraMovesPanelUI : MonoBehaviour
    {
        [SerializeField] LevelSession session;
        [SerializeField] GameObject root;
        [SerializeField] TMP_Text subtitleText;
        [SerializeField] Button buyButton;
        [SerializeField] TMP_Text buyText;
        [SerializeField] Button declineButton;
        [SerializeField] TMP_Text coinsText;

        [Header("Metinler")]
        [SerializeField] string subtitle = "Hedefe az kaldı!\nKalan: {0}";
        [SerializeField] string buyLabel = "+{0} HAMLE  ({1} altın)";
        [SerializeField] string notEnoughLabel = "YETERSİZ ALTIN";
        [SerializeField] string coinsLabel = "Altının: {0}";
        [Tooltip("Kirli tezgâh hedefinin adı.")]
        [SerializeField] string dirtLabel = "Leke";
        [SerializeField] string iceLabel = "Buz";
        [SerializeField] string potLabel = "Tencere";

        void Awake()
        {
            root.SetActive(false);
            buyButton.onClick.AddListener(() => session.BuyExtraMoves());
            declineButton.onClick.AddListener(session.DeclineExtraMoves);
        }

        void OnEnable() => session.StateChanged += OnStateChanged;
        void OnDisable() => session.StateChanged -= OnStateChanged;

        void OnStateChanged(LevelState state)
        {
            bool show = state == LevelState.OutOfMoves;
            root.SetActive(show);
            if (!show) return;

            var remaining = new System.Text.StringBuilder();
            foreach (var g in session.Goals)
                if (!g.IsComplete) remaining.Append($"{g.Ingredient.displayName} ×{g.Remaining}  ");
            if (session.DirtGoal != null && !session.DirtGoal.IsComplete)
                remaining.Append($"{dirtLabel} ×{session.DirtGoal.Remaining}  ");
            if (session.IceGoal != null && !session.IceGoal.IsComplete)
                remaining.Append($"{iceLabel} ×{session.IceGoal.Remaining}  ");
            if (session.PotGoal != null && !session.PotGoal.IsComplete)
                remaining.Append($"{potLabel} ×{session.PotGoal.Remaining}  ");
            subtitleText.text = string.Format(subtitle, remaining.ToString().Trim());

            bool canBuy = session.CanBuyExtraMoves;
            buyButton.interactable = canBuy;
            buyText.text = canBuy ? string.Format(buyLabel, session.ExtraMovesAmount, session.ExtraMovesPrice) : notEnoughLabel;
            coinsText.text = string.Format(coinsLabel, PlayerProgress.Coins);
        }
    }
}
