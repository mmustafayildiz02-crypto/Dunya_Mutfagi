using System.Collections.Generic;
using UnityEngine;

namespace DunyaMutfagi.Core
{
    /// <summary>
    /// Küf engeli kuralları (saf mantık; BoardController ve denge simülatörü ortak kullanır):
    /// - Küflü taş kaydırılamaz, eşleşmeye katılmaz, taşla birlikte düşer.
    /// - Yanındaki (4 komşu) bir taş patlarsa ya da bir güçlendiricinin etki alanına girerse küf temizlenir;
    ///   taş patlamaz, normale döner.
    /// - Oyuncu belirli sayıda hamle boyunca hiç küf temizlemezse küf bir komşu taşa yayılır.
    /// </summary>
    public static class MoldRules
    {
        static readonly Vector2Int[] Neighbours = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        /// <summary>Küf tutabilir mi? Renkli, güçlendiricisiz ve henüz küflü olmayan taş.</summary>
        public static bool CanGrowOn(Board board, Vector2Int p) =>
            board.IsInside(p) && board[p] >= 0 && board.GetSpecial(p) == SpecialKind.None && !board.IsMoldy(p);

        /// <summary>Seviye başında tahtanın alt yarısına rastgele küf ekler. Eklenen hücreleri döner.</summary>
        public static List<Vector2Int> Seed(Board board, int count, System.Random rng)
        {
            var candidates = new List<Vector2Int>();
            int rows = Mathf.Max(1, board.Height / 2);
            foreach (var p in board.AllCells())
                if (p.y < rows && CanGrowOn(board, p)) candidates.Add(p);

            var seeded = new List<Vector2Int>();
            for (int i = 0; i < count && candidates.Count > 0; i++)
            {
                int idx = rng.Next(candidates.Count);
                var p = candidates[idx];
                candidates.RemoveAt(idx);
                board.SetMold(p, true);
                seeded.Add(p);
            }
            return seeded;
        }

        /// <summary>
        /// Patlatılacak hücreleri ikiye ayırır: küflü hücreler patlamaz, temizlenir (cleaned);
        /// patlayan hücrelerin komşusu olan küflü taşlar da temizlenir. cells'ten küflü hücreler çıkarılır.
        /// Küfü board üzerinde siler ve temizlenen hücreleri döner.
        /// </summary>
        public static HashSet<Vector2Int> ExtractAndClean(Board board, HashSet<Vector2Int> cells)
        {
            var cleaned = new HashSet<Vector2Int>();
            foreach (var c in cells)
                if (board.IsMoldy(c)) cleaned.Add(c);
            cells.ExceptWith(cleaned);

            foreach (var c in cells)
                foreach (var d in Neighbours)
                {
                    var n = c + d;
                    if (board.IsInside(n) && board.IsMoldy(n) && !cells.Contains(n)) cleaned.Add(n);
                }

            foreach (var c in cleaned) board.SetMold(c, false);
            return cleaned;
        }

        /// <summary>
        /// Hamle sonu yayılma sayacı. Bu hamlede küf temizlendiyse sayaç sıfırlanır; temizlenmediyse artar ve
        /// spreadEvery'ye ulaşınca küf rastgele bir komşu taşa yayılır (en fazla maxMold hücre).
        /// Küfün yayıldığı hücreyi döner; yayılmadıysa null.
        /// </summary>
        public static Vector2Int? AfterMove(Board board, bool cleanedThisMove, ref int movesWithoutCleaning,
            int spreadEvery, int maxMold, System.Random rng)
        {
            if (cleanedThisMove || board.MoldCount == 0)
            {
                movesWithoutCleaning = 0;
                return null;
            }
            movesWithoutCleaning++;
            if (movesWithoutCleaning < Mathf.Max(1, spreadEvery)) return null;
            movesWithoutCleaning = 0;
            if (board.MoldCount >= maxMold) return null;
            return Spread(board, rng);
        }

        /// <summary>Rastgele bir küflü taştan rastgele bir uygun komşuya küf yayar.</summary>
        public static Vector2Int? Spread(Board board, System.Random rng)
        {
            var targets = new List<Vector2Int>();
            var seen = new HashSet<Vector2Int>();
            foreach (var p in board.AllCells())
            {
                if (!board.IsMoldy(p)) continue;
                foreach (var d in Neighbours)
                {
                    var n = p + d;
                    if (CanGrowOn(board, n) && seen.Add(n)) targets.Add(n);
                }
            }
            if (targets.Count == 0) return null;
            var target = targets[rng.Next(targets.Count)];
            board.SetMold(target, true);
            return target;
        }

        /// <summary>
        /// Tahtayı hazır eşleşmesiz ve en az bir hamlesi olacak şekilde doldurur; küf yerinde kalır.
        /// Küf yüzünden hamle bulunamıyorsa arada bir küflü taş temizlenir (sonsuz döngüye karşı).
        /// </summary>
        public static void FillPlayable(Board board, int typeCount, System.Random rng)
        {
            int tries = 0;
            do
            {
                board.FillWithoutMatches(typeCount, rng);
                if (++tries % 30 == 0)
                {
                    var moldy = MoldyCells(board);
                    if (moldy.Count > 0) board.SetMold(moldy[rng.Next(moldy.Count)], false);
                }
            } while (!board.HasPossibleMove());
        }

        /// <summary>Küflü hücrelerin listesi (karıştırmada korumak için).</summary>
        public static List<Vector2Int> MoldyCells(Board board)
        {
            var list = new List<Vector2Int>();
            foreach (var p in board.AllCells())
                if (board.IsMoldy(p)) list.Add(p);
            return list;
        }
    }
}
