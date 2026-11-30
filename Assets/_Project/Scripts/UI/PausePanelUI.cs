using TMPro;
using DunyaMutfagi.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DunyaMutfagi.UI
{
    /// <summary>
    /// Pause paneli: Devam, Yeniden Başla, Ana Menü (+ Ayarlar). Seviye ortasında çıkış
    /// can kaybettirecekse önceden uyarır. Android geri tuşu / Esc ile de açılıp kapanır.
    /// </summary>
    public class PausePanelUI : MonoBehaviour
    {
        [SerializeField] LevelSession session;
        [SerializeField] GamePause pause;
        [SerializeField] Button openButton;
        [SerializeField] GameObject root;
        [SerializeField] TMP_Text warningText;
        [SerializeField] Button resumeButton;
        [SerializeField] Button restartButton;
        [SerializeField] Button menuButton;
        [SerializeField] Button settingsButton;
        [SerializeField] SettingsPanelUI settings;

        [SerializeField] string heartWarning = "Yeniden başlarsan ya da çıkarsan 1 can kaybedersin.";

        public bool IsOpen => root.activeSelf;

        void Awake()
        {
            root.SetActive(false);
            openButton.onClick.AddListener(Open);
            resumeButton.onClick.AddListener(Close);
            restartButton.onClick.AddListener(() => { Close(); session.AbandonAndRestart(); });
            menuButton.onClick.AddListener(() => { Close(); session.AbandonToMenu(); });
            if (settingsButton != null && settings != null) settingsButton.onClick.AddListener(settings.Open);
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;
            if (settings != null && settings.IsOpen) settings.Close();
            else if (IsOpen) Close();
            else Open();
        }

        public void Open()
        {
            if (IsOpen || session.State != LevelState.Playing) return;
            pause.Pause();
            root.SetActive(true);
            warningText.text = session.LeavingCostsHeart ? heartWarning : "";
        }

        public void Close()
        {
            if (!IsOpen) return;
            root.SetActive(false);
            pause.Resume();
        }
    }
}
