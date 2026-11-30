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
            session.StateChanged += OnStateChanged;
        }

        void OnDisable()
        {
            session.Changed -= Refresh;
            session.StateChanged -= OnStateChanged;
        }

        void Start()
        {
            goalItemTemplate.gameObject.SetActive(false);
            // Pause ve Ayarlar sonraki adımlarda bağlanacak
            BuildGoals();
            Refresh();
        }

        void OnStateChanged(LevelState state)
        {
            // Restart'ta hedefler yeniden oluşturulur
            if (state == LevelState.Playing) BuildGoals();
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
        }

        void Refresh()
        {
            movesText.text = session.MovesLeft.ToString();
            foreach (var item in items) item.Refresh();
        }
    }
}
