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

        [Header("Hamle cezası")]
        [Tooltip("Bir engel hamle götürünce (ör. tencere taşması) HAMLE panelinin altında kısa süre \"−3\" yazar.")]
        [SerializeField] Color penaltyColor = new Color(0.9f, 0.2f, 0.15f);
        [SerializeField] float penaltyDuration = 1.2f;
        [Tooltip("Yazının panelin altına göre konumu (panel yüksekliği cinsinden).")]
        [SerializeField] float penaltyOffset = 0.5f;

        readonly List<GoalItemUI> items = new List<GoalItemUI>();
        Image movesPanel;
        Color movesPanelColor;
        int lastMoves = -1;
        Coroutine movesPunch;
        TMP_Text penaltyText;
        Coroutine penaltyRoutine;
        int penaltyTotal;

        void OnEnable()
        {
            session.Changed += Refresh;
            session.Restarted += OnRestarted;
            session.MovesPenalized += OnMovesPenalized;
        }

        void OnDisable()
        {
            session.Changed -= Refresh;
            session.Restarted -= OnRestarted;
            session.MovesPenalized -= OnMovesPenalized;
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
            var all = new List<LevelSession.GoalProgress>(session.Goals);
            if (session.DirtGoal != null) all.Add(session.DirtGoal);
            if (session.IceGoal != null) all.Add(session.IceGoal);
            if (session.PotGoal != null) all.Add(session.PotGoal);
            foreach (var goal in all)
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

        /// <summary>Hamle cezası: HAMLE panelinin altında kırmızı "−N" belirir, aşağı kayarak söner. Aynı anda gelen cezalar toplanır.</summary>
        void OnMovesPenalized(int lost)
        {
            if (!isActiveAndEnabled) return;
            if (penaltyText == null) penaltyText = CreatePenaltyText();
            if (penaltyRoutine != null) StopCoroutine(penaltyRoutine);
            else penaltyTotal = 0;
            penaltyTotal += lost;
            penaltyText.text = $"-{penaltyTotal}";
            penaltyRoutine = StartCoroutine(PenaltyRoutine());
        }

        TMP_Text CreatePenaltyText()
        {
            // HAMLE sayısının kopyası: aynı font ve boyut; panelin altına, yerleşim düzeninin dışında
            var panel = (RectTransform)movesText.transform.parent;
            var copy = Instantiate(movesText, panel);
            copy.name = "MovesPenalty";
            var layout = copy.gameObject.AddComponent<LayoutElement>();
            layout.ignoreLayout = true;
            var rt = copy.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(panel.rect.width, panel.rect.height * 0.6f);
            copy.color = penaltyColor;
            copy.outlineColor = Color.white;
            copy.outlineWidth = 0.25f;
            copy.raycastTarget = false;
            copy.gameObject.SetActive(false);
            return copy;
        }

        System.Collections.IEnumerator PenaltyRoutine()
        {
            var rt = penaltyText.rectTransform;
            float height = ((RectTransform)rt.parent).rect.height;
            float startY = -height * penaltyOffset;
            penaltyText.gameObject.SetActive(true);
            for (float t = 0f; t < penaltyDuration; t += Time.unscaledDeltaTime)
            {
                float k = t / penaltyDuration;
                rt.anchoredPosition = new Vector2(0f, startY - height * 0.25f * k);
                // Belirirken zıplar, son üçte birde söner
                rt.localScale = Vector3.one * (k < 0.15f ? Mathf.Lerp(1.6f, 1f, k / 0.15f) : 1f);
                penaltyText.alpha = k < 0.66f ? 1f : Mathf.Lerp(1f, 0f, (k - 0.66f) / 0.34f);
                yield return null;
            }
            penaltyText.gameObject.SetActive(false);
            penaltyRoutine = null;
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
