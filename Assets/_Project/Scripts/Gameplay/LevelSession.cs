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

    /// <summary>Malzeme dışı hedefin engeli (Ingredient boş olan hedefler).</summary>
    public enum ObstacleGoal
    {
        None,
        Dirt,
        Ice,
        Pot,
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
            /// <summary>Engel hedefinde (Ingredient boş) hangi engel: leke, buz ya da tencere.</summary>
            public ObstacleGoal Obstacle;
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

        /// <summary>Bir engel oyuncuya hamle kaybettirdiğinde (kaybedilen hamle). Ör. tencere taşması; UI "−3" gösterir.</summary>
        public event Action<int> MovesPenalized;

        public BoardController Board => board;
        public LevelData Level => board != null ? board.Level : null;
        public LevelState State { get; private set; }
        public int MovesLeft { get; private set; }
        /// <summary>Bu denemede yapılan hamle sayısı (seviyeden çıkınca can kaybı için).</summary>
        public int MovesMade { get; private set; }
        public int LastReward { get; private set; }
        /// <summary>Malzeme hedefleri (her birinin Ingredient'ı dolu).</summary>
        public IReadOnlyList<GoalProgress> Goals => goals;
        /// <summary>Kirli tezgâh hedefi: temizlenecek leke sayısı (Ingredient boş). Seviyede leke yoksa null.</summary>
        public GoalProgress DirtGoal { get; private set; }
        /// <summary>Buz kalıbı hedefi: kırılacak buz bloğu sayısı (Ingredient boş). Seviyede buz yoksa null.</summary>
        public GoalProgress IceGoal { get; private set; }
        /// <summary>Taşan tencere hedefi: ocaktan alınacak tencere sayısı (Ingredient boş). Seviyede tencere yoksa null.</summary>
        public GoalProgress PotGoal { get; private set; }
        public bool AllGoalsComplete => goals.TrueForAll(g => g.IsComplete)
            && (DirtGoal == null || DirtGoal.IsComplete) && (IceGoal == null || IceGoal.IsComplete)
            && (PotGoal == null || PotGoal.IsComplete);

        readonly List<GoalProgress> goals = new List<GoalProgress>();

        void Awake() => ResetState();

        void OnEnable()
        {
            if (board == null) return;
            board.MoveUsed += OnMoveUsed;
            board.IngredientsCollected += OnIngredientsCollected;
            board.BoardSettled += OnBoardSettled;
            board.DirtCleaned += OnDirtCleaned;
            board.IceCracked += OnIceCracked;
            board.PotRemoved += OnPotRemoved;
            board.PotOverflowed += OnPotOverflowed;
        }

        void OnDisable()
        {
            if (board == null) return;
            board.MoveUsed -= OnMoveUsed;
            board.IngredientsCollected -= OnIngredientsCollected;
            board.BoardSettled -= OnBoardSettled;
            board.DirtCleaned -= OnDirtCleaned;
            board.IceCracked -= OnIceCracked;
            board.PotRemoved -= OnPotRemoved;
            board.PotOverflowed -= OnPotOverflowed;
        }

        void ResetState()
        {
            goals.Clear();
            DirtGoal = null;
            IceGoal = null;
            PotGoal = null;
            State = LevelState.Playing;
            LastReward = 0;
            MovesMade = 0;
            var level = Level;
            if (level == null) return;

            MovesLeft = level.moves;
            foreach (var g in level.goals)
                goals.Add(new GoalProgress { Ingredient = g.ingredient, Target = g.amount });

            int dirt = CellPatterns.Cells(level.dirtPattern, level.width, level.height).Count;
            if (dirt > 0) DirtGoal = new GoalProgress { Target = dirt, Obstacle = ObstacleGoal.Dirt };

            int ice = CellPatterns.Cells(level.icePattern, level.width, level.height).Count;
            if (ice > 0) IceGoal = new GoalProgress { Target = ice, Obstacle = ObstacleGoal.Ice };

            int pots = CellPatterns.Cells(level.potPattern, level.width, level.height).Count;
            if (pots > 0) PotGoal = new GoalProgress { Target = pots, Obstacle = ObstacleGoal.Pot };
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

        void OnDirtCleaned(Vector2Int cell)
        {
            if (State != LevelState.Playing || DirtGoal == null || DirtGoal.IsComplete) return;
            DirtGoal.Collected++;
            Changed?.Invoke();
        }

        void OnIceCracked(Vector2Int cell, int layersLeft)
        {
            if (layersLeft > 0 || State != LevelState.Playing || IceGoal == null || IceGoal.IsComplete) return;
            IceGoal.Collected++;
            Changed?.Invoke();
        }

        void OnPotRemoved(Vector2Int cell)
        {
            if (State != LevelState.Playing || PotGoal == null || PotGoal.IsComplete) return;
            PotGoal.Collected++;
            Changed?.Invoke();
        }

        /// <summary>Tencere taştı: oyuncu hamle kaybeder. Hamle biterse karar tahta durulunca verilir.</summary>
        void OnPotOverflowed(Vector2Int cell)
        {
            if (State != LevelState.Playing) return;
            int lost = Mathf.Min(MovesLeft, PotRules.OverflowPenalty);
            MovesLeft -= lost;
            if (lost > 0) MovesPenalized?.Invoke(lost);
            if (MovesLeft == 0) board.InputEnabled = false;
            Changed?.Invoke();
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
