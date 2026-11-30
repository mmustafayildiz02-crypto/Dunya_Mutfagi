using DunyaMutfagi.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace DunyaMutfagi.UI
{
    /// <summary>Seviye sonu paneli: "Kazandın!" ya da "Hamle Bitti" + Tekrar butonu.</summary>
    public class ResultPanelUI : MonoBehaviour
    {
        [SerializeField] LevelSession session;
        [SerializeField] GameObject root;
        [SerializeField] Text titleText;
        [SerializeField] Text subtitleText;
        [SerializeField] Button retryButton;

        [Header("Metinler")]
        [SerializeField] string winTitle = "KAZANDIN!";
        [SerializeField] string winSubtitle = "{0} hazır, afiyet olsun!";
        [SerializeField] string loseTitle = "HAMLE BİTTİ";
        [SerializeField] string loseSubtitle = "Biraz daha malzeme lazım.";

        void Awake()
        {
            root.SetActive(false);
            retryButton.onClick.AddListener(session.Restart);
        }

        void OnEnable() => session.StateChanged += OnStateChanged;
        void OnDisable() => session.StateChanged -= OnStateChanged;

        void OnStateChanged(LevelState state)
        {
            root.SetActive(state != LevelState.Playing);
            if (state == LevelState.Won)
            {
                titleText.text = winTitle;
                subtitleText.text = string.Format(winSubtitle, session.Level.dishName);
            }
            else if (state == LevelState.Lost)
            {
                titleText.text = loseTitle;
                subtitleText.text = loseSubtitle;
            }
        }
    }
}
