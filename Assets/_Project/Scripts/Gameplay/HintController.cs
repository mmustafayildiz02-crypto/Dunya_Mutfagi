using DunyaMutfagi.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DunyaMutfagi.Gameplay
{
    /// <summary>
    /// Oyuncu bir süre hamle yapmazsa en iyi takasın iki taşını birbirine doğru hafifçe sallar.
    /// Herhangi bir dokunuş sayacı sıfırlar.
    /// </summary>
    public class HintController : MonoBehaviour
    {
        [SerializeField] LevelSession session;
        [Tooltip("İpucu gösterilmeden önce beklenen boşta kalma süresi (sn).")]
        [SerializeField] float idleDelay = 5f;
        [Tooltip("İpucu tekrar aralığı (sn).")]
        [SerializeField] float repeatInterval = 2.5f;

        /// <summary>Eğitim gibi durumlarda ipucunu kapatmak için.</summary>
        public bool HintsEnabled { get; set; } = true;

        float idleTime;
        float nextHintAt;
        Coroutine nudgeA, nudgeB;
        Tile hintA, hintB;

        BoardController Board => session.Board;

        void Update()
        {
            var pointer = Pointer.current;
            bool touched = pointer != null && pointer.press.isPressed;
            bool canHint = HintsEnabled && session.State == LevelState.Playing
                           && Board.Board != null && !Board.IsBusy && Board.InputEnabled;

            if (touched || !canHint)
            {
                idleTime = 0f;
                nextHintAt = 0f;
                StopHint();
                return;
            }

            idleTime += Time.deltaTime;
            if (idleTime < idleDelay || idleTime < nextHintAt) return;

            nextHintAt = idleTime + repeatInterval;
            ShowHint();
        }

        public void ShowHint()
        {
            var level = Board.Level;
            bool IsGoal(int type)
            {
                var ingredient = level.ingredients[type];
                foreach (var g in session.Goals)
                    if (g.Ingredient == ingredient && !g.IsComplete) return true;
                return false;
            }

            if (!HintFinder.TryFindBestMove(Board.Board, IsGoal, out var a, out var b)) return;
            var ta = Board.GetTile(a);
            var tb = Board.GetTile(b);
            if (ta == null || tb == null) return;

            Vector3 dir = Board.GridToLocal(b) - Board.GridToLocal(a);
            StopHint();
            hintA = ta;
            hintB = tb;
            nudgeA = StartCoroutine(ta.Nudge(dir.normalized));
            nudgeB = StartCoroutine(tb.Nudge(-dir.normalized));
        }

        /// <summary>Süren ipucu animasyonunu durdurur ve taşları yerine oturtur.</summary>
        public void StopHint()
        {
            if (nudgeA != null) StopCoroutine(nudgeA);
            if (nudgeB != null) StopCoroutine(nudgeB);
            nudgeA = nudgeB = null;
            if (hintA != null) hintA.ResetVisualOffset();
            if (hintB != null) hintB.ResetVisualOffset();
            hintA = hintB = null;
        }
    }
}
