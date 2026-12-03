using TMPro;
using System.Collections;
using DunyaMutfagi.Core;
using DunyaMutfagi.Economy;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DunyaMutfagi.Gameplay
{
    /// <summary>
    /// İlk seviye eğitimi: el işaretiyle tek bir takas gösterilir (yalnızca o takas yapılabilir),
    /// ardından hedef paneli tanıtılır. Bir kez görülünce kayda işlenir.
    /// </summary>
    public class TutorialController : MonoBehaviour
    {
        [SerializeField] LevelSession session;
        [SerializeField] HintController hints;
        [Tooltip("Eğitimin gösterileceği seviye kimliği.")]
        [SerializeField] string levelId = "TR_Manti";

        [Header("UI")]
        [SerializeField] RectTransform canvasRect;
        [SerializeField] GameObject root;
        [SerializeField] TMP_Text bubbleText;
        [SerializeField] RectTransform hand;
        [Tooltip("Hedef paneli; ikinci adımda el buraya işaret eder.")]
        [SerializeField] RectTransform goalsPanel;

        [Header("Metinler")]
        [SerializeField] string swapText = "Malzemeleri kaydırarak\n3'lü eşleştir!";
        [SerializeField] string goalText = "Hedef: {0}\ntopla!";
        [SerializeField] float goalStepDuration = 2.5f;
        [Tooltip("Küflü ilk seviyede bir kez gösterilir.")]
        [SerializeField] string moldText = "Küf yayılıyor!\nYanındaki taşı patlat.";
        [SerializeField] float moldStepDuration = 3f;
        [Tooltip("Lekeli ilk seviyede bir kez gösterilir.")]
        [SerializeField] string dirtText = "Tezgâh kirli!\nÜstünde taş patlat.";
        [Tooltip("Streç filmli ilk seviyede bir kez gösterilir.")]
        [SerializeField] string filmText = "Streçli taş kaymaz.\nEşleştir, filmi yırt!";
        [Tooltip("Buzlu ilk seviyede bir kez gösterilir.")]
        [SerializeField] string iceText = "Buzun yanında eşleştir,\nbuzu kır!";
        [Tooltip("Tencereli ilk seviyede bir kez gösterilir.")]
        [SerializeField] string potText = "Tencere taşmadan\nyanında eşleştir!";

        bool moveDone;
        bool aborted;

        public bool IsRunning { get; private set; }

        BoardController Board => session.Board;

        void Awake() => root.SetActive(false);

        void OnEnable()
        {
            Board.MoveUsed += OnMoveUsed;
            session.Restarted += Abort;
        }

        void OnDisable()
        {
            Board.MoveUsed -= OnMoveUsed;
            session.Restarted -= Abort;
        }

        void OnMoveUsed() => moveDone = true;

        IEnumerator Start()
        {
            if (session.Level == null) yield break;
            if (session.Level.HasMold && !PlayerProgress.MoldTutorialDone)
            {
                yield return ObstacleIntro(p => Board.Board.IsMoldy(p), moldText, () => PlayerProgress.MoldTutorialDone = true);
                yield break;
            }
            if (session.Level.HasDirt && !PlayerProgress.DirtTutorialDone)
            {
                yield return ObstacleIntro(p => Board.Board.IsDirty(p), dirtText, () => PlayerProgress.DirtTutorialDone = true);
                yield break;
            }
            if (session.Level.HasFilm && !PlayerProgress.FilmTutorialDone)
            {
                yield return ObstacleIntro(p => Board.Board.IsFilmed(p), filmText, () => PlayerProgress.FilmTutorialDone = true);
                yield break;
            }
            if (session.Level.HasIce && !PlayerProgress.IceTutorialDone)
            {
                yield return ObstacleIntro(p => Board.Board.IsIce(p), iceText, () => PlayerProgress.IceTutorialDone = true);
                yield break;
            }
            if (session.Level.HasPot && !PlayerProgress.PotTutorialDone)
            {
                yield return ObstacleIntro(p => Board.Board.IsPot(p), potText, () => PlayerProgress.PotTutorialDone = true);
                yield break;
            }
            if (PlayerProgress.TutorialDone || session.Level.id != levelId) yield break;

            // Tahta kurulup taşlar yerine otursun
            while (Board.Board == null) yield return null;
            yield return new WaitForSeconds(0.4f);
            while (Board.IsBusy) yield return null;

            if (!HintFinder.TryFindBestMove(Board.Board, null, out var a, out var b)) yield break;

            IsRunning = true;
            hints.HintsEnabled = false;
            Board.SwapFilter = (x, y) => (x == a && y == b) || (x == b && y == a);
            root.SetActive(true);

            // 1) Takas
            bubbleText.text = swapText;
            moveDone = false;
            Vector2 from = ToCanvas(Board.GridToWorld(a));
            Vector2 to = ToCanvas(Board.GridToWorld(b));
            float t = 0f;
            while (!moveDone && !aborted)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Repeat(t, 1.4f) / 1.4f;
                float slide = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((k - 0.2f) / 0.55f));
                hand.anchoredPosition = Vector2.Lerp(from, to, slide);
                hand.localScale = Vector3.one * (k < 0.2f ? Mathf.Lerp(1.2f, 1f, k / 0.2f) : 1f);
                yield return null;
            }
            Board.SwapFilter = null;
            if (aborted) { Finish(markDone: false); yield break; }

            // 2) Hedef paneli
            var parts = new System.Collections.Generic.List<string>();
            foreach (var g in session.Goals) parts.Add($"{g.Target} {g.Ingredient.displayName}");
            bubbleText.text = string.Format(goalText, string.Join(" ve ", parts));
            Vector2 goalPos = ToCanvas(goalsPanel);
            float until = Time.unscaledTime + goalStepDuration;
            while (Time.unscaledTime < until && !aborted)
            {
                hand.anchoredPosition = goalPos + Vector2.down * (110f + Mathf.Sin(Time.unscaledTime * 6f) * 15f);
                hand.localScale = Vector3.one;
                var pointer = Pointer.current;
                if (pointer != null && pointer.press.wasPressedThisFrame && Time.unscaledTime > until - goalStepDuration + 0.5f) break;
                yield return null;
            }
            Finish(markDone: !aborted);
        }

        /// <summary>
        /// Engel tanıtımı (küf, kirli tezgâh): el engelli bir hücreyi gösterir, balonda tek satır.
        /// Dokununca ya da hamle yapınca kapanır; yarıda kesilmediyse markDone çağrılır.
        /// </summary>
        IEnumerator ObstacleIntro(System.Func<Vector2Int, bool> isObstacle, string text, System.Action markDone)
        {
            while (Board.Board == null) yield return null;
            yield return new WaitForSeconds(0.5f);
            while (Board.IsBusy) yield return null;

            Vector2Int? cell = null;
            foreach (var p in Board.Board.AllCells())
                if (isObstacle(p)) { cell = p; break; }
            if (!cell.HasValue) yield break;

            IsRunning = true;
            hints.HintsEnabled = false;
            root.SetActive(true);
            bubbleText.text = text;
            moveDone = false;
            Vector2 target = ToCanvas(Board.GridToWorld(cell.Value));
            float start = Time.unscaledTime;
            while (!moveDone && !aborted && Time.unscaledTime < start + moldStepDuration)
            {
                hand.anchoredPosition = target + Vector2.down * (90f + Mathf.Sin(Time.unscaledTime * 6f) * 15f);
                hand.localScale = Vector3.one;
                var pointer = Pointer.current;
                if (pointer != null && pointer.press.wasPressedThisFrame && Time.unscaledTime > start + 0.5f) break;
                yield return null;
            }
            root.SetActive(false);
            hints.HintsEnabled = true;
            IsRunning = false;
            if (!aborted) markDone();
        }

        void Abort() => aborted = true;

        void Finish(bool markDone)
        {
            root.SetActive(false);
            hints.HintsEnabled = true;
            IsRunning = false;
            if (markDone) PlayerProgress.TutorialDone = true;
        }

        Vector2 ToCanvas(Vector3 world)
        {
            var screen = Camera.main.WorldToScreenPoint(world);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out var local);
            return local;
        }

        Vector2 ToCanvas(RectTransform target)
        {
            var screen = RectTransformUtility.WorldToScreenPoint(null, target.position);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out var local);
            return local;
        }
    }
}
