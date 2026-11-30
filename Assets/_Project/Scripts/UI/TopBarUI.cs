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
        [SerializeField] Text movesText;
        [SerializeField] Transform goalContainer;
        [SerializeField] GoalItemUI goalItemTemplate;
        [SerializeField] Button pauseButton;
        [SerializeField] Button settingsButton;

        readonly List<GoalItemUI> items = new List<GoalItemUI>();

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
            movesText.text = session.MovesLeft.ToString();
            foreach (var item in items) item.Refresh();
        }
    }
}
