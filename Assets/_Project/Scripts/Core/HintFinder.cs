using System;
using UnityEngine;

namespace DunyaMutfagi.Core
{
    /// <summary>
    /// İpucu için "en iyi" takası bulur (saf mantık). Öncelik: güçlendirici kombosu / Şapka,
    /// güçlendirici oluşturan eşleşme, hedef malzemeyi toplayan eşleşme, uzun eşleşme.
    /// </summary>
    public static class HintFinder
    {
        public static bool TryFindBestMove(Board board, Func<int, bool> isGoalType, out Vector2Int a, out Vector2Int b)
        {
            a = b = default;
            int bestScore = int.MinValue;

            foreach (var p in board.AllCells())
            {
                foreach (var dir in new[] { Vector2Int.right, Vector2Int.up })
                {
                    var q = p + dir;
                    if (!board.IsValidSwap(p, q)) continue;
                    int score = Score(board, p, q, isGoalType);
                    if (score > bestScore) { bestScore = score; a = p; b = q; }
                }
            }
            return bestScore != int.MinValue;
        }

        static int Score(Board board, Vector2Int p, Vector2Int q, Func<int, bool> isGoalType)
        {
            var sp = board.GetSpecial(p);
            var sq = board.GetSpecial(q);
            if (sp != SpecialKind.None && sq != SpecialKind.None) return 1000;
            if (sp == SpecialKind.Hat || sq == SpecialKind.Hat) return 900;

            board.Swap(p, q);
            var matches = MatchFinder.FindAll(board);
            board.Swap(p, q);

            int score = 0;
            foreach (var spawn in SpecialResolver.DetectSpawns(matches, q, p))
                score += spawn.Kind == SpecialKind.Hat ? 300 : spawn.Kind == SpecialKind.Pot ? 200 : 150;
            foreach (var m in matches)
                score += m.Length * (isGoalType != null && isGoalType(m.Type) ? 10 : 3);

            // Küfü temizleyen hamleler öne çıksın (yayılmayı durdurur)
            var cleaned = new System.Collections.Generic.HashSet<Vector2Int>();
            foreach (var m in matches)
                foreach (var c in m.Cells)
                    foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                    {
                        var n = c + d;
                        if (board.IsInside(n) && board.IsMoldy(n)) cleaned.Add(n);
                    }
            score += cleaned.Count * 25;
            return score;
        }
    }
}
