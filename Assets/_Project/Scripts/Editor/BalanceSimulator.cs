using System;
using System.Collections.Generic;
using System.Linq;
using DunyaMutfagi.Core;
using DunyaMutfagi.Data;
using UnityEngine;

namespace DunyaMutfagi.EditorTools
{
    /// <summary>
    /// Seviye dengesi simülasyonu: <see cref="BoardController"/>'ın oyun akışının animasyonsuz, saf C# kopyası.
    /// İki bot oynatır: "Rastgele" herhangi bir geçerli hamleyi, "Uzman" ipucu sisteminin en iyi hamlesini seçer.
    /// Gerçek oyuncu ikisinin arasındadır. +5 hamle teklifi ve başlangıç güçlendiricileri hesaba katılmaz.
    ///
    /// BoardController'daki akış (takas, güçlendirici birleşimleri, zincirleme, karıştırma) değişirse burası da
    /// güncellenmeli. Kalibrasyon: 2026-11-30'da rehberdeki eski sonuçları ±4 puan içinde tutturdu.
    /// </summary>
    public class BalanceSimulator
    {
        public struct Result
        {
            public int Games;
            public int Wins;
            /// <summary>Kazanılan oyunlarda kalan ortalama hamle.</summary>
            public float AverageMovesLeft;
            public float WinRate => Games > 0 ? (float)Wins / Games : 0f;
        }

        readonly LevelData level;
        readonly int moves;
        readonly int typeCount;
        readonly int[] goalOfType;

        Board board;
        System.Random rng;
        int[] collected;

        /// <param name="movesOverride">Verilirse seviyedeki hamle sayısı yerine bu kullanılır (deneme için).</param>
        public BalanceSimulator(LevelData level, int? movesOverride = null)
        {
            this.level = level;
            moves = movesOverride ?? level.moves;
            typeCount = level.ingredients.Count;
            goalOfType = new int[typeCount];
            for (int t = 0; t < typeCount; t++)
                goalOfType[t] = level.goals.FindIndex(g => g.ingredient == level.ingredients[t]);
        }

        /// <summary>Aynı tohumlarla her çalıştırmada aynı sonucu verir.</summary>
        public Result Run(int games, bool expert, int seed = 1000)
        {
            int wins = 0;
            long movesLeft = 0;
            for (int i = 0; i < games; i++)
            {
                int left = PlayOne(expert, seed + i);
                if (left < 0) continue;
                wins++;
                movesLeft += left;
            }
            return new Result { Games = games, Wins = wins, AverageMovesLeft = wins > 0 ? (float)movesLeft / wins : 0f };
        }

        /// <summary>Tek oyun oynar; kazanırsa kalan hamle sayısını, kaybederse -1 döndürür.</summary>
        int PlayOne(bool expert, int seed)
        {
            rng = new System.Random(seed);
            collected = new int[level.goals.Count];
            Build();

            for (int m = 0; m < moves; m++)
            {
                bool found = expert
                    ? HintFinder.TryFindBestMove(board, t => t >= 0 && goalOfType[t] >= 0, out var a, out var b)
                    : TryRandomMove(out a, out b);
                if (!found || !board.IsValidSwap(a, b)) { Build(); m--; continue; } // oyunda da karıştırılır

                // BoardController.SwapRoutine: a'daki taş b'ye kayar
                board.Swap(a, b);
                var sa = board.GetSpecial(a);
                var sb = board.GetSpecial(b);
                if (sa == SpecialKind.Hat || sb == SpecialKind.Hat || (sa != SpecialKind.None && sb != SpecialKind.None))
                    ActivateSwapSpecials(moved: b, other: a);
                ResolveCascade(moved: b, other: a);

                if (GoalsDone()) return moves - m - 1;
            }
            return -1;
        }

        bool GoalsDone()
        {
            for (int i = 0; i < collected.Length; i++)
                if (collected[i] < level.goals[i].amount) return false;
            return true;
        }

        void Build()
        {
            board = new Board(level.width, level.height);
            do { board.FillWithoutMatches(typeCount, rng); } while (!board.HasPossibleMove());
        }

        bool TryRandomMove(out Vector2Int a, out Vector2Int b)
        {
            var options = new List<(Vector2Int, Vector2Int)>();
            foreach (var p in board.AllCells())
                foreach (var d in new[] { Vector2Int.right, Vector2Int.up })
                {
                    var q = p + d;
                    if (!board.IsInside(q) || !board.IsValidSwap(p, q)) continue;
                    options.Add((p, q));
                    options.Add((q, p));
                }
            a = b = default;
            if (options.Count == 0) return false;
            (a, b) = options[rng.Next(options.Count)];
            return true;
        }

        // ---------- BoardController akışının kopyası ----------

        void ActivateSwapSpecials(Vector2Int moved, Vector2Int other)
        {
            var sMoved = board.GetSpecial(moved);
            var sOther = board.GetSpecial(other);
            var cells = new HashSet<Vector2Int> { moved, other };
            var activated = new HashSet<Vector2Int> { moved, other };

            if (sMoved == SpecialKind.Hat && sOther == SpecialKind.Hat)
            {
                cells.UnionWith(board.AllCells());
            }
            else if (sMoved == SpecialKind.Hat || sOther == SpecialKind.Hat)
            {
                var hat = sMoved == SpecialKind.Hat ? moved : other;
                var partner = hat == moved ? other : moved;
                var partnerKind = board.GetSpecial(partner);
                if (partnerKind == SpecialKind.None)
                {
                    SpecialResolver.AddAllOfType(board, cells, board[partner]);
                }
                else
                {
                    int type = SpecialResolver.MostCommonType(board);
                    foreach (var c in board.AllCells().ToList())
                    {
                        if (board[c] != type || board.GetSpecial(c) != SpecialKind.None) continue;
                        var kind = partnerKind.IsKnife()
                            ? (rng.Next(2) == 0 ? SpecialKind.KnifeHorizontal : SpecialKind.KnifeVertical)
                            : partnerKind;
                        board.SetSpecial(c, kind);
                        cells.Add(c);
                    }
                    activated.Remove(partner);
                }
            }
            else
            {
                cells.UnionWith(SpecialResolver.ComboArea(board, sMoved, sOther, moved));
            }

            Clear(cells, new List<SpecialSpawn>(), activated);
        }

        void ResolveCascade(Vector2Int? moved, Vector2Int? other)
        {
            var matches = MatchFinder.FindAll(board);
            while (matches.Count > 0)
            {
                var spawns = SpecialResolver.DetectSpawns(matches, moved, other);
                Clear(MatchFinder.CollectCells(matches), spawns, new HashSet<Vector2Int>());
                moved = other = null;
                matches = MatchFinder.FindAll(board);
            }
            if (!board.HasPossibleMove()) Build();
        }

        void Clear(HashSet<Vector2Int> cells, List<SpecialSpawn> spawns, HashSet<Vector2Int> activated)
        {
            var protectedCells = new HashSet<Vector2Int>();
            foreach (var s in spawns)
            {
                protectedCells.Add(s.Position);
                if (board.GetSpecial(s.Position) != SpecialKind.None && activated.Add(s.Position))
                    cells.UnionWith(SpecialResolver.EffectArea(board, s.Position));
            }
            SpecialResolver.Expand(board, cells, protectedCells, activated);

            // Oyundaki gibi say: renkli taşlar (güçlendiriciler dahil) sayılır, Şapka sayılmaz
            foreach (var c in cells)
            {
                int t = board[c];
                if (t >= 0 && goalOfType[t] >= 0) collected[goalOfType[t]]++;
                board.ClearCell(c);
            }
            foreach (var s in spawns)
            {
                board[s.Position] = s.Type;
                board.SetSpecial(s.Position, s.Kind);
            }
            board.Collapse();
            board.Refill(typeCount, rng);
        }
    }
}
