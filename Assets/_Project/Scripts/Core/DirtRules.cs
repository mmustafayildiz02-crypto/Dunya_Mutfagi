using System.Collections.Generic;
using UnityEngine;

namespace DunyaMutfagi.Core
{
    /// <summary>
    /// Kirli tezgâh engeli kuralları (saf mantık; BoardController ve denge simülatörü ortak kullanır):
    /// - Leke hücrenin zeminindedir: taşlar düşer, kayar ya da karışır ama leke yerinde kalır.
    /// - Üstündeki taş patlarsa (eşleşme ya da güçlendirici etkisi) leke temizlenir. Tek kattır, yayılmaz.
    /// - Seviye, malzeme hedeflerine ek olarak bütün lekeler temizlenince kazanılır.
    /// </summary>
    public static class DirtRules
    {
        /// <summary>Deseni tahtaya uygular (önceki lekeler silinir). Lekeli hücre sayısını döner.</summary>
        public static int Apply(Board board, CellPattern pattern)
        {
            foreach (var p in board.AllCells()) board.SetDirty(p, false);
            var cells = CellPatterns.Cells(pattern, board.Width, board.Height);
            foreach (var p in cells) board.SetDirty(p, true);
            return cells.Count;
        }

        /// <summary>
        /// Patlayan hücrelerin altındaki lekeleri siler ve temizlenen hücreleri döner.
        /// Küflü taş patlamadığı için popped, küflü hücreler çıkarıldıktan sonra verilmelidir.
        /// </summary>
        public static List<Vector2Int> Clean(Board board, IEnumerable<Vector2Int> popped)
        {
            var cleaned = new List<Vector2Int>();
            foreach (var p in popped)
            {
                if (!board.IsInside(p) || !board.IsDirty(p)) continue;
                board.SetDirty(p, false);
                cleaned.Add(p);
            }
            return cleaned;
        }
    }
}
