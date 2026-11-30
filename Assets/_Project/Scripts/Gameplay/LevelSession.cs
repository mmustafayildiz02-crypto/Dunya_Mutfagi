using System;
using System.Collections;
using System.Collections.Generic;
using DunyaMutfagi.Core;
using DunyaMutfagi.Data;
using DunyaMutfagi.Economy;
using UnityEngine;

namespace DunyaMutfagi.Gameplay
{
    public enum LevelState
    {
        Playing,
        /// <summary>Hamle bitti, hedef tamamlanmadı: +5 hamle teklifi bekleniyor.</summary>
        OutOfMoves,
        Won,
        Lost,
    }

    /// <summary>
    /// Bir seviyenin oyun içi durumu: kalan hamle, hedef ilerlemesi, kazanma/kaybetme,
    /// +5 hamle teklifi, kazanma bonusu ve ödül (GDD 6). Karar, taşlar tamamen durulunca verilir.
    /// </summary>
    public class LevelSession : MonoBehaviour
    {
        public class GoalProgress
        {
            public IngredientData Ingredient;
            public int Target;
            public int Collected;
            public int Remaining => Mathf.Max(0, Target - Collected);
            public bool IsComplete => Collected >= Target;
        }

        [SerializeField] BoardController board;
        [Tooltip("Kazanma bonusu başlamadan önce tabak ve şefin sevinmesi için bekleme (sn).")]
        [SerializeField] float bonusStartDelay = 0.6f;

        /// <summary>Hamle ya da hedef sayıları değiştiğinde (UI yenilemesi için).</summary>
        public event Action Changed;

        /// <summary>Durum değiştiğinde (Playing / OutOfMoves / Won / Lost).</summary>
        public event Action<LevelState> StateChanged;

        /// <summary>Seviye baştan başlatıldığında (tabak, hedefler vb. yeniden kurulur).</summary>
        public event Action Restarted;

        /// <summary>Sonuç paneli gösterilmeye hazır (kazanınca bonus ve ödülden sonra).</summary>
        public event Action<LevelState> ResultReady;

        public BoardController Board => board;
        public LevelData Level => board != null ? board.Level : null;
        public LevelState State { get; private set; }
        public int MovesLeft { get; private set; }
        /// <summary>Bu denemede yapılan hamle sayısı (seviyeden çıkınca can kaybı için).</summary>
        public int MovesMade { get; private set; }
        public int LastReward { get; private set; }
        public IReadOnlyList<GoalProgress> Goals => goals;
        public bool AllGoalsComplete => goals.TrueForAll(g => g.IsComplete);

        readonly List<GoalProgress> goals = new List<GoalProgress>();

        void Awake() => ResetState();

        void OnEnable()
        {
            if (board == null) return;
            board.MoveUsed += OnMoveUsed;
            board.IngredientsCollected += OnIngredientsCollected;
            board.BoardSettled += OnBoardSettled;
        }

        void OnDisable()
        {
            if (board == null) return;
            board.MoveUsed -= OnMoveUsed;
            board.IngredientsCollected -= OnIngredientsCollected;
            board.BoardSettled -= OnBoardSettled;
        }

        void ResetState()
        {
            goals.Clear();
            State = LevelState.Playing;
            LastReward = 0;
            MovesMade = 0;
            var level = Level;
            if (level == null) return;

            MovesLeft = level.moves;
            foreach (var g in level.goals)
                goals.Add(new GoalProgress { Ingredient = g.ingredient, Target = g.amount });
        }

        /// <summary>Seviyeyi tekrar oynamak için can gerekir.</summary>
        public bool CanRestart => PlayerProgress.Hearts > 0;

        /// <summary>Seviyeyi baştan başlatır (yeni tahta, hamle ve hedefler sıfırlanır).</summary>
        public void Restart()
        {
            if (!CanRestart) return;
            StopAllCoroutines();
            ResetState();
            board.ResetBoard();
            Restarted?.Invoke();
            Changed?.Invoke();
            StateChanged?.Invoke(State);
        }

        // ---------- Seviye ortasında çıkış ----------

        /// <summary>Seviye ortasında yeniden başlamak ya da çıkmak can kaybettirir mi? (En az bir hamle yapıldıysa.)</summary>
        public bool LeavingCostsHeart => (State == LevelState.Playing || State == LevelState.OutOfMoves) && MovesMade > 0;

        /// <summary>Pause'dan "Yeniden Başla": gerekiyorsa 1 can düşer; can kalmadıysa ana menüye döner.</summary>
        public void AbandonAndRestart()
        {
            if (LeavingCostsHeart) PlayerProgress.LoseHeart();
            if (CanRestart) Restart();
            else Flow.GameFlow.LoadMainMenu();
        }

        /// <summary>Pause'dan "Ana Menü": gerekiyorsa 1 can düşer.</summary>
        public void AbandonToMenu()
        {
            if (LeavingCostsHeart) PlayerProgress.LoseHeart();
            Flow.GameFlow.LoadMainMenu();
        }

        // ---------- +5 Hamle teklifi ----------

        public int ExtraMovesPrice => PlayerProgress.Config.extraMovesPrice;
        public int ExtraMovesAmount => PlayerProgress.Config.extraMovesAmount;
        public bool CanBuyExtraMoves => State == LevelState.OutOfMoves && PlayerProgress.CanAfford(ExtraMovesPrice);

        public bool BuyExtraMoves()
        {
            if (State != LevelState.OutOfMoves || !PlayerProgress.TrySpend(ExtraMovesPrice)) return false;
            MovesLeft += ExtraMovesAmount;
            State = LevelState.Playing;
            board.InputEnabled = true;
            Changed?.Invoke();
            StateChanged?.Invoke(State);
            return true;
        }

        public void DeclineExtraMoves()
        {
            if (State != LevelState.OutOfMoves) return;
            PlayerProgress.LoseHeart();
            SetState(LevelState.Lost);
            ResultReady?.Invoke(LevelState.Lost);
        }

        // ---------- Tahta olayları ----------

        void OnMoveUsed()
        {
            if (State != LevelState.Playing) return;
            MovesMade++;
            MovesLeft = Mathf.Max(0, MovesLeft - 1);
            // Son hamle: zincirleme patlamalar bitene kadar yeni hamleye izin verme
            if (MovesLeft == 0) board.InputEnabled = false;
            Changed?.Invoke();
        }

        void OnIngredientsCollected(IngredientData ingredient, int count)
        {
            if (State != LevelState.Playing) return;
            bool changed = false;
            foreach (var g in goals)
            {
                if (g.Ingredient != ingredient || g.IsComplete) continue;
                g.Collected = Mathf.Min(g.Target, g.Collected + count);
                changed = true;
            }
            if (changed) Changed?.Invoke();
        }

        void OnBoardSettled()
        {
            if (State != LevelState.Playing) return;

            if (AllGoalsComplete)
            {
                SetState(LevelState.Won);
                StartCoroutine(WinRoutine());
            }
            else if (MovesLeft <= 0)
            {
                SetState(LevelState.OutOfMoves);
            }
        }

        /// <summary>Kalan hamleler güçlendiriciye dönüşüp patlar, sonra ödül verilir (GDD 6).</summary>
        IEnumerator WinRoutine()
        {
            int movesLeft = MovesLeft;
            yield return new WaitForSeconds(bonusStartDelay);
            if (movesLeft > 0)
            {
                yield return board.PlayBonus(movesLeft, () => { MovesLeft = Mathf.Max(0, MovesLeft - 1); Changed?.Invoke(); });
            }

            var config = PlayerProgress.Config;
            LastReward = config.winBaseReward + config.rewardPerMoveLeft * movesLeft;
            PlayerProgress.AddCoins(LastReward);
            PlayerProgress.MarkCompleted(Level);
            ResultReady?.Invoke(LevelState.Won);
        }

        void SetState(LevelState state)
        {
            State = state;
            board.InputEnabled = false;
            StateChanged?.Invoke(state);
        }
    }
}
