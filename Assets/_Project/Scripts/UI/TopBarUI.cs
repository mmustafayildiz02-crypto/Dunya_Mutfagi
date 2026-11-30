using TMPro;
using System.Collections.Generic;
using DunyaMutfagi.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace DunyaMutfagi.UI
{
    /// <summary>
    /// Oyun ekranı üst barı (referans görsel): Pause, HAMLE paneli, hedef paneli, Ayarlar.
    /// Hedef öğeleri, sahnedeki pasif şablondan seviyedeki hedef sayısı kadar çoğaltılır.
    /// </summary>
    public class TopBarUI : MonoBehaviour
    {
        [SerializeField] LevelSession session;
        [SerializeField] TMP_Text movesText;
        [SerializeField] Transform goalContainer;
        [SerializeField] GoalItemUI goalItemTemplate;
        [SerializeField] Button pauseButton;
        [SerializeField] Button settingsButton;

        [Header("Az hamle uyarısı")]
        [Tooltip("Kalan hamle bu sayıya inince HAMLE paneli kırmızı nabız gibi atar.")]
        [SerializeField] int lowMovesThreshold = 5;
        [SerializeField] Color lowMovesColor = new Color(0.9f, 0.25f, 0.2f);
        [Tooltip("Nabız hızı (atım/sn).")]
        [SerializeField] float pulseRate = 1.6f;
        [SerializeField] float pulseScale = 0.08f;
        [Tooltip("Hamle azaldığında sayının zıplama oranı.")]
        [SerializeField] float movePunch = 0.3f;

        readonly List<GoalItemUI> items = new List<GoalItemUI>();
        Image movesPanel;
        Color movesPanelColor;
        int lastMoves = -1;
        Coroutine movesPunch;

        void OnEnable()
        {
            session.Changed += Refresh;
            session.Restarted += OnRestarted;
        }

        void OnDisable()
        {
            session.Changed -= Refresh;
            session.Restarted -= OnRestarted;
        }

        void Awake()
        {
            movesPanel = movesText.transform.parent.GetComponent<Image>();
            if (movesPanel != null) movesPanelColor = movesPanel.color;
        }

        void Start()
        {
            goalItemTemplate.gameObject.SetActive(false);
            // Pause ve Ayarlar sonraki adımlarda bağlanacak
            BuildGoals();
            Refresh();
        }

        void OnRestarted()
        {
            BuildGoals();
            Refresh();
        }

        void BuildGoals()
        {
            foreach (var item in items) Destroy(item.gameObject);
            items.Clear();
            foreach (var goal in session.Goals)
            {
                var item = Instantiate(goalItemTemplate, goalContainer);
                item.gameObject.SetActive(true);
                item.Bind(goal);
                items.Add(item);
            }
            FitGoals();
        }

        /// <summary>
        /// Hedefler panele sığmazsa (ör. 3 hedefli seviyeler) öğeleri orantılı küçültür.
        /// </summary>
        void FitGoals()
        {
            var layout = goalContainer.GetComponent<HorizontalLayoutGroup>();
            var panel = goalContainer as RectTransform;
            if (layout == null || panel == null || items.Count == 0) return;

            float itemWidth = ((RectTransform)goalItemTemplate.transform).sizeDelta.x;
            float spacing = (items.Count - 1) * layout.spacing;
            float available = panel.rect.width - layout.padding.horizontal - spacing;
            float needed = items.Count * itemWidth;
            float scale = needed > available && available > 0f ? available / needed : 1f;

            layout.childScaleWidth = true;
            layout.childScaleHeight = true;
            foreach (var item in items) item.transform.localScale = Vector3.one * scale;
        }

        void Refresh()
        {
            int moves = session.MovesLeft;
            movesText.text = moves.ToString();
            foreach (var item in items) item.Refresh();

            if (lastMoves >= 0 && moves < lastMoves && isActiveAndEnabled)
            {
                if (movesPunch != null) StopCoroutine(movesPunch);
                movesPunch = StartCoroutine(UiTween.Punch(movesText.transform, Vector3.one, movePunch, 0.3f));
            }
            lastMoves = moves;
        }

        bool LowOnMoves => session.State == LevelState.Playing && session.MovesLeft > 0 && session.MovesLeft <= lowMovesThreshold;

        void Update()
        {
            if (movesPanel == null) return;
            var panel = movesPanel.transform;
            if (!LowOnMoves)
            {
                movesPanel.color = movesPanelColor;
                panel.localScale = Vector3.one;
                return;
            }
            // 0..1 arası nabız; unscaled: duraklatılınca da görünür kalsın
            float beat = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * pulseRate * 2f * Mathf.PI);
            movesPanel.color = Color.Lerp(movesPanelColor, lowMovesColor, 0.45f + 0.55f * beat);
            panel.localScale = Vector3.one * (1f + pulseScale * beat);
        }
    }
}
