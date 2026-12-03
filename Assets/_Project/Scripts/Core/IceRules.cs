using System.Collections.Generic;
using UnityEngine;

namespace DunyaMutfagi.Core
{
    /// <summary>
    /// Buz kalıbı engeli kuralları (saf mantık; BoardController ve denge simülatörü ortak kullanır):
    /// - Buz bloğu hücrede taş yerine durur: kaydırılamaz, eşleşmez, taşlar gibi aşağı düşer.
    /// - Yanındaki (4 komşu) bir taş patlarsa ya da bir güçlendiricinin etki alanına girerse bir katı çatlar;
    ///   bir temizlemede en fazla bir kat. Son kat da kırılınca hücre boşalır, yeni taş düşer.
    /// - Yerleşim sabit desendir (CellPattern); seviye bütün buzlar kırılınca kazanılır ("Buz" hedefi).
    /// </summary>
    public static class IceRules
    {
        public const int MaxLayers = 2;

        static readonly Vector2Int[] Neighbours = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        /// <summary>Deseni tahtaya verilen katta buz olarak uygular (önceki buzlar silinir). Buz sayısını döner.</summary>
        public static int Apply(Board board, CellPattern pattern, int layers)
        {
            foreach (var p in board.AllCells())
                if (board.IsIce(p)) board.SetIce(p, 0);
            if (pattern == CellPattern.None) return 0;

            layers = Mathf.Clamp(layers, 1, MaxLayers);
            var cells = CellPatterns.Cells(pattern, board.Width, board.Height);
            foreach (var p in cells) board.SetIce(p, layers);
            return cells.Count;
        }

        /// <summary>
        /// Patlatılacak hücrelerden buzları çıkarır; onları ve patlayan taşların komşusu olan buzları birer kat çatlatır.
        /// Çatlayan hücreleri ve kalan katlarını döner (0 = kırıldı, hücre artık boş).
        /// </summary>
        public static List<(Vector2Int cell, int layersLeft)> ExtractAndCrack(Board board, HashSet<Vector2Int> cells)
        {
            var hit = new HashSet<Vector2Int>();
            foreach (var c in cells)
                if (board.IsInside(c) && board.IsIce(c)) hit.Add(c);
            cells.ExceptWith(hit);

            foreach (var c in cells)
                foreach (var d in Neighbours)
                {
                    var n = c + d;
                    if (board.IsInside(n) && board.IsIce(n)) hit.Add(n);
                }

            var result = new List<(Vector2Int, int)>();
            foreach (var c in hit)
            {
                int left = board.IceLayers(c) - 1;
                board.SetIce(c, left);
                result.Add((c, left));
            }
            return result;
        }

        /// <summary>Bu eşleşme hücrelerinin patlaması kaç buz katını çatlatır? (İpucu ve Uzman bot için.)</summary>
        public static int CountAdjacent(Board board, IEnumerable<Vector2Int> popped)
        {
            var hit = new HashSet<Vector2Int>();
            foreach (var c in popped)
                foreach (var d in Neighbours)
                {
                    var n = c + d;
                    if (board.IsInside(n) && board.IsIce(n)) hit.Add(n);
                }
            return hit.Count;
        }
    }
}
