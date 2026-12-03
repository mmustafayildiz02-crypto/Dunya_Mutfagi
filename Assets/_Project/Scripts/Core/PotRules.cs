using System.Collections.Generic;
using UnityEngine;

namespace DunyaMutfagi.Core
{
    /// <summary>
    /// Taşan tencere engeli kuralları (saf mantık; BoardController ve denge simülatörü ortak kullanır):
    /// - Tencere hücrede taş yerine durur: kaydırılamaz, eşleşmez, taşlar gibi aşağı düşer.
    /// - Yanındaki (4 komşu) bir taş patlarsa ya da bir güçlendiricinin etki alanına girerse ocaktan alınır;
    ///   hücre boşalır, yeni taş düşer. Seviye bütün tencereler alınınca kazanılır ("Tencere" hedefi).
    /// - Her oyuncu hamlesinden sonra sayaçlar bir azalır; 0'a inen tencere taşar: oyuncu hamle kaybeder,
    ///   sayaç başa döner.
    /// - Yerleşim sabit desendir (CellPattern).
    /// </summary>
    public static class PotRules
    {
        /// <summary>Tencere taşınca kaybedilen hamle.</summary>
        public const int OverflowPenalty = 3;
        public const int MinTimer = 3;
        public const int MaxTimer = 9;

        static readonly Vector2Int[] Neighbours = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        /// <summary>Deseni tahtaya verilen sayaçla tencere olarak uygular (önceki tencereler silinir). Tencere sayısını döner.</summary>
        public static int Apply(Board board, CellPattern pattern, int timer)
        {
            foreach (var p in board.AllCells())
                if (board.IsPot(p)) board.SetPot(p, 0);
            if (pattern == CellPattern.None) return 0;

            timer = Mathf.Clamp(timer, MinTimer, MaxTimer);
            var cells = CellPatterns.Cells(pattern, board.Width, board.Height);
            foreach (var p in cells) board.SetPot(p, timer);
            return cells.Count;
        }

        /// <summary>
        /// Patlatılacak hücrelerden tencereleri çıkarır; onları ve patlayan taşların komşusu olan tencereleri
        /// ocaktan alır (hücre boşalır). Alınan hücreleri döner.
        /// </summary>
        public static List<Vector2Int> ExtractAndRemove(Board board, HashSet<Vector2Int> cells)
        {
            var hit = new HashSet<Vector2Int>();
            foreach (var c in cells)
                if (board.IsInside(c) && board.IsPot(c)) hit.Add(c);
            cells.ExceptWith(hit);

            foreach (var c in cells)
                foreach (var d in Neighbours)
                {
                    var n = c + d;
                    if (board.IsInside(n) && board.IsPot(n)) hit.Add(n);
                }

            var removed = new List<Vector2Int>(hit);
            foreach (var c in removed) board.SetPot(c, 0);
            return removed;
        }

        /// <summary>
        /// Oyuncu hamlesinin sonu: her tencerenin sayacı bir azalır; 0'a inen taşar ve sayacı resetTimer'a döner.
        /// Taşan hücreleri döner (her biri OverflowPenalty hamle götürür).
        /// </summary>
        public static List<Vector2Int> Tick(Board board, int resetTimer)
        {
            resetTimer = Mathf.Clamp(resetTimer, MinTimer, MaxTimer);
            var overflowed = new List<Vector2Int>();
            foreach (var p in board.AllCells())
            {
                if (!board.IsPot(p)) continue;
                int left = board.PotTimer(p) - 1;
                if (left <= 0)
                {
                    overflowed.Add(p);
                    left = resetTimer;
                }
                board.SetPot(p, left);
            }
            return overflowed;
        }

        /// <summary>Bu eşleşme hücrelerinin patlaması hangi tencereleri ocaktan alır? (İpucu ve Uzman bot için.)</summary>
        public static HashSet<Vector2Int> Adjacent(Board board, IEnumerable<Vector2Int> popped)
        {
            var hit = new HashSet<Vector2Int>();
            foreach (var c in popped)
                foreach (var d in Neighbours)
                {
                    var n = c + d;
                    if (board.IsInside(n) && board.IsPot(n)) hit.Add(n);
                }
            return hit;
        }
    }
}
