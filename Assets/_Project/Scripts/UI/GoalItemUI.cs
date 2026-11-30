using DunyaMutfagi.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace DunyaMutfagi.UI
{
    /// <summary>Hedef panelindeki tek bir malzeme: ikon (yoksa yer tutucu renk) + kalan sayı / tamamlandı işareti.</summary>
    public class GoalItemUI : MonoBehaviour
    {
        [SerializeField] Image icon;
        [SerializeField] Text countText;
        [SerializeField] GameObject doneMark;

        LevelSession.GoalProgress goal;

        public void Bind(LevelSession.GoalProgress goal)
        {
            this.goal = goal;
            if (goal.Ingredient.icon != null)
            {
                icon.sprite = goal.Ingredient.icon;
                icon.color = Color.white;
            }
            else
            {
                icon.color = goal.Ingredient.placeholderColor;
            }
            Refresh();
        }

        public void Refresh()
        {
            if (goal == null) return;
            countText.text = goal.Remaining.ToString();
            countText.gameObject.SetActive(!goal.IsComplete);
            if (doneMark != null) doneMark.SetActive(goal.IsComplete);
        }
    }
}
