using TMPro;
using DunyaMutfagi.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace DunyaMutfagi.UI
{
    /// <summary>Hedef panelindeki tek bir malzeme: ikon (yoksa yer tutucu renk) + kalan sayı / tamamlandı işareti.</summary>
    public class GoalItemUI : MonoBehaviour
    {
        [SerializeField] Image icon;
        [SerializeField] TMP_Text countText;
        [SerializeField] GameObject doneMark;

        [Header("Zıplama")]
        [Tooltip("Sayı azaldığında ikonun büyüme oranı.")]
        [SerializeField] float countPunch = 0.25f;
        [Tooltip("Hedef tamamlandığında tik işaretinin büyüme oranı.")]
        [SerializeField] float donePunch = 0.6f;
        [SerializeField] float punchTime = 0.3f;

        LevelSession.GoalProgress goal;
        int lastRemaining = -1;
        Coroutine iconPunch;
        Coroutine donePunchRoutine;

        public void Bind(LevelSession.GoalProgress goal)
        {
            this.goal = goal;
            lastRemaining = -1; // ilk Refresh zıplatmasın
            if (goal.Ingredient.icon != null)
            {
                icon.sprite = goal.Ingredient.icon;
                icon.type = Image.Type.Simple; // şablondaki yuvarlak kare 9-slice; ikon olduğu gibi çizilsin
                icon.preserveAspect = true;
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

            bool decreased = lastRemaining >= 0 && goal.Remaining < lastRemaining;
            bool justCompleted = decreased && goal.Remaining == 0;
            lastRemaining = goal.Remaining;
            if (!decreased || !isActiveAndEnabled) return;

            Restart(ref iconPunch, icon.transform, countPunch);
            if (justCompleted && doneMark != null) Restart(ref donePunchRoutine, doneMark.transform, donePunch);
        }

        void Restart(ref Coroutine routine, Transform target, float amount)
        {
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(UiTween.Punch(target, Vector3.one, amount, punchTime));
        }
    }
}
