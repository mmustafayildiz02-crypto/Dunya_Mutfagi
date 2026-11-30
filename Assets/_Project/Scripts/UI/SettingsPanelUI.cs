using TMPro;
using DunyaMutfagi.Economy;
using DunyaMutfagi.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace DunyaMutfagi.UI
{
    /// <summary>Ayarlar: Müzik, Ses Efektleri ve Titreşim aç/kapa. Oyun içinde açılınca oyunu duraklatır.</summary>
    public class SettingsPanelUI : MonoBehaviour
    {
        [System.Serializable]
        public class ToggleRow
        {
            public Button button;
            public TMP_Text text;
            public Image background;
            public string label;
        }

        [SerializeField] GameObject root;
        [SerializeField] Button openButton;
        [SerializeField] Button closeButton;
        [SerializeField] ToggleRow music;
        [SerializeField] ToggleRow sfx;
        [SerializeField] ToggleRow vibration;
        [Tooltip("Oyun sahnesinde verilirse panel açıkken oyun durur (ana menüde boş bırakılır).")]
        [SerializeField] GamePause pause;
        [SerializeField] Color onColor = new Color(0.36f, 0.73f, 0.30f);
        [SerializeField] Color offColor = new Color(0.62f, 0.62f, 0.62f);

        public bool IsOpen => root.activeSelf;

        void Awake()
        {
            root.SetActive(false);
            if (openButton != null) openButton.onClick.AddListener(Open);
            closeButton.onClick.AddListener(Close);
            music.button.onClick.AddListener(() => { PlayerProgress.MusicOn = !PlayerProgress.MusicOn; Refresh(); });
            sfx.button.onClick.AddListener(() => { PlayerProgress.SfxOn = !PlayerProgress.SfxOn; Refresh(); });
            vibration.button.onClick.AddListener(() => { PlayerProgress.VibrationOn = !PlayerProgress.VibrationOn; Refresh(); });
        }

        public void Open()
        {
            if (IsOpen) return;
            if (pause != null) pause.Pause();
            root.SetActive(true);
            Refresh();
        }

        public void Close()
        {
            if (!IsOpen) return;
            root.SetActive(false);
            if (pause != null) pause.Resume();
        }

        void Refresh()
        {
            Apply(music, PlayerProgress.MusicOn);
            Apply(sfx, PlayerProgress.SfxOn);
            Apply(vibration, PlayerProgress.VibrationOn);
        }

        void Apply(ToggleRow row, bool on)
        {
            row.text.text = $"{row.label}: {(on ? "AÇIK" : "KAPALI")}";
            row.background.color = on ? onColor : offColor;
        }
    }
}
