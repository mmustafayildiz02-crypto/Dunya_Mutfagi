using System;
using System.Collections.Generic;
using DunyaMutfagi.Core;
using DunyaMutfagi.Data;
using UnityEngine;

namespace DunyaMutfagi.Gameplay
{
    public enum LevelState { Playing, Won, Lost }

    /// <summary>
    /// Bir seviyenin oyun içi durumu: kalan hamle, hedef ilerlemesi, kazanma/kaybetme.
    /// BoardController olaylarını dinler; karar, taşlar tamamen durulunca verilir.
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

        /// <summary>Hamle ya da hedef sayıları değiştiğinde (UI yenilemesi için).</summary>
        public event Action Changed;

        /// <summary>Seviye Kazanıldı / Kaybedildi durumuna geçtiğinde.</summary>
        public event Action<LevelState> StateChanged;

        public BoardController Board => board;
        public LevelData Level => board != null ? board.Level : null;
        public LevelState State { get; private set; }
        public int MovesLeft { get; private set; }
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
            var level = Level;
            if (level == null) return;

            MovesLeft = level.moves;
            foreach (var g in level.goals)
                goals.Add(new GoalProgress { Ingredient = g.ingredient, Target = g.amount });
        }

        /// <summary>Seviyeyi baştan başlatır (yeni tahta, hamle ve hedefler sıfırlanır).</summary>
        public void Restart()
        {
            ResetState();
            board.ResetBoard();
            Changed?.Invoke();
            StateChanged?.Invoke(State);
        }

        void OnMoveUsed()
        {
            if (State != LevelState.Playing) return;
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

            if (AllGoalsComplete) SetState(LevelState.Won);
            else if (MovesLeft <= 0) SetState(LevelState.Lost);
        }

        void SetState(LevelState state)
        {
            State = state;
            board.InputEnabled = false;
            StateChanged?.Invoke(state);
        }
    }
}
