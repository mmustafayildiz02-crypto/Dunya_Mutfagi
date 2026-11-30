using TMPro;
using DunyaMutfagi.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace DunyaMutfagi.Menu
{
    /// <summary>Ana menü üst barı: can (ve bir sonraki cana kalan süre) + altın.</summary>
    public class MenuTopBarUI : MonoBehaviour
    {
        [SerializeField] TMP_Text heartsText;
        [SerializeField] TMP_Text heartTimerText;
        [SerializeField] TMP_Text coinsText;
        [SerializeField] string fullLabel = "DOLU";

        float nextTick;

        void OnEnable()
        {
            PlayerProgress.Changed += Refresh;
            Refresh();
        }

        void OnDisable() => PlayerProgress.Changed -= Refresh;

        void Update()
        {
            // Can sayacı gerçek zamanlı akar
            if (Time.unscaledTime < nextTick) return;
            nextTick = Time.unscaledTime + 0.5f;
            Refresh();
        }

        void Refresh()
        {
            heartsText.text = PlayerProgress.Hearts.ToString();
            coinsText.text = PlayerProgress.Coins.ToString("N0");
            var left = PlayerProgress.TimeToNextHeart;
            heartTimerText.text = left.HasValue ? $"{(int)left.Value.TotalMinutes:00}:{left.Value.Seconds:00}" : fullLabel;
        }
    }
}
