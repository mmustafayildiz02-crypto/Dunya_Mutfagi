using TMPro;
using System.Collections;
using DunyaMutfagi.Economy;
using DunyaMutfagi.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace DunyaMutfagi.UI
{
    /// <summary>Seviye sonu paneli: "Kazandın!" + altın ödülü ya da "Hamle Bitti" + kalan can; Tekrar, Devam ve Menü.</summary>
    public class ResultPanelUI : MonoBehaviour
    {
        [SerializeField] LevelSession session;
        [SerializeField] GameObject root;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text subtitleText;
        [SerializeField] Button retryButton;
        [Tooltip("Ana menüye dönüş (boş bırakılabilir).")]
        [SerializeField] Button menuButton;
        [Tooltip("Devam: menüye dönüp son ülkenin tarif listesini açar ya da sıradaki ülkeye uçar (boş bırakılabilir).")]
        [SerializeField] Button continueButton;
        [Tooltip("Kazanınca panel en az bu kadar geç açılır; tabak ve şef sevinci görünsün (sn).")]
        [SerializeField] float minWinDelay = 1.8f;

        [Header("Metinler")]
        [SerializeField] string winTitle = "KAZANDIN!";
        [SerializeField] string winSubtitle = "{0} hazır, afiyet olsun!\n+{1} altın";
        [SerializeField] string loseTitle = "HAMLE BİTTİ";
        [SerializeField] string loseSubtitle = "Biraz daha malzeme lazım.\nKalan can: {0}";
        [SerializeField] string retryLabel = "TEKRAR";
        [SerializeField] string noHeartsLabel = "CAN YOK";

        TMP_Text retryText;
        float wonAt;

        void Awake()
        {
            root.SetActive(false);
            retryText = retryButton.GetComponentInChildren<TMP_Text>();
            retryButton.onClick.AddListener(session.Restart);
            if (menuButton != null) menuButton.onClick.AddListener(Flow.GameFlow.LoadMainMenu);
            if (continueButton != null) continueButton.onClick.AddListener(Flow.GameFlow.ContinueJourney);
        }

        void OnEnable()
        {
            session.StateChanged += OnStateChanged;
            session.ResultReady += OnResultReady;
            session.Restarted += Hide;
        }

        void OnDisable()
        {
            session.StateChanged -= OnStateChanged;
            session.ResultReady -= OnResultReady;
            session.Restarted -= Hide;
        }

        void OnStateChanged(LevelState state)
        {
            if (state == LevelState.Won) wonAt = Time.time;
        }

        void Hide()
        {
            StopAllCoroutines();
            root.SetActive(false);
        }

        void OnResultReady(LevelState state)
        {
            StopAllCoroutines();
            float wait = state == LevelState.Won ? Mathf.Max(0f, minWinDelay - (Time.time - wonAt)) : 0f;
            StartCoroutine(ShowAfter(state, wait));
        }

        IEnumerator ShowAfter(LevelState state, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            root.SetActive(true);
            if (state == LevelState.Won)
            {
                titleText.text = winTitle;
                subtitleText.text = string.Format(winSubtitle, session.Level.dishName, session.LastReward);
            }
            else
            {
                titleText.text = loseTitle;
                subtitleText.text = string.Format(loseSubtitle, PlayerProgress.Hearts);
            }
            bool canRetry = session.CanRestart;
            retryButton.interactable = canRetry;
            if (retryText != null) retryText.text = canRetry ? retryLabel : noHeartsLabel;
        }
    }
}
