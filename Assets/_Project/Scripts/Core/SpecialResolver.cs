using System.Collections.Generic;
using UnityEngine;

namespace DunyaMutfagi.Core
{
    /// <summary>Bir eşleşme grubundan doğacak güçlendirici.</summary>
    public struct SpecialSpawn
    {
        public Vector2Int Position;
        public SpecialKind Kind;
        public int Type;
    }

    /// <summary>
    /// Güçlendirici kuralları (saf mantık, görselden bağımsız):
    /// eşleşme şeklinden güçlendirici tespiti, etki alanları, zincirleme tetikleme ve kombolar (GDD 5).
    /// </summary>
    public static class SpecialResolver
    {
        // ---------- Tespit ----------

        /// <summary>
        /// Kesişen aynı tip dizileri gruplar ve her gruptan çıkacak güçlendiriciyi belirler:
        /// 5'li düz → Şapka, T/L → Tencere, 4'lü düz → Bıçak (dizinin doğrultusunda).
        /// Güçlendirici, oyuncunun hareket ettirdiği hücrede (moved, sonra other) doğar.
        /// </summary>
        public static List<SpecialSpawn> DetectSpawns(List<Match> matches, Vector2Int? moved, Vector2Int? other)
        {
            var spawns = new List<SpecialSpawn>();
            foreach (var group in GroupMatches(matches))
            {
                int maxLen = 0;
                Match longest = null;
                bool hasH = false, hasV = false;
                var cells = new HashSet<Vector2Int>();
                foreach (var m in group)
                {
                    if (m.Length > maxLen) { maxLen = m.Length; longest = m; }
                    if (m.Axis == MatchAxis.Horizontal) hasH = true; else hasV = true;
                    cells.UnionWith(m.Cells);
                }

                SpecialKind kind;
                if (maxLen >= 5) kind = SpecialKind.Hat;
                else if (hasH && hasV) kind = SpecialKind.Pot;
                else if (maxLen == 4) kind = longest.Axis == MatchAxis.Horizontal ? SpecialKind.KnifeHorizontal : SpecialKind.KnifeVertical;
                else continue;

                Vector2Int pos;
                if (moved.HasValue && cells.Contains(moved.Value)) pos = moved.Value;
                else if (other.HasValue && cells.Contains(other.Value)) pos = other.Value;
                else if (hasH && hasV && TryFindIntersection(group, out var cross)) pos = cross;
                else pos = longest.Cells[longest.Length / 2];

                spawns.Add(new SpecialSpawn
                {
                    Position = pos,
                    Kind = kind,
                    Type = kind == SpecialKind.Hat ? Board.NoColor : group[0].Type,
                });
            }
            return spawns;
        }

        /// <summary>Aynı tipte ve ortak hücresi olan dizileri tek grupta toplar (T/L şekilleri).</summary>
        static List<List<Match>> GroupMatches(List<Match> matches)
        {
            int n = matches.Count;
            var parent = new int[n];
            for (int i = 0; i < n; i++) parent[i] = i;
            int Find(int i) { while (parent[i] != i) i = parent[i] = parent[parent[i]]; return i; }

            for (int i = 0; i < n; i++)
                for (int j = i + 1; j < n; j++)
                    if (matches[i].Type == matches[j].Type && Intersects(matches[i], matches[j]))
                        parent[Find(i)] = Find(j);

            var groups = new Dictionary<int, List<Match>>();
            for (int i = 0; i < n; i++)
            {
                int root = Find(i);
                if (!groups.TryGetValue(root, out var list)) groups[root] = list = new List<Match>();
                list.Add(matches[i]);
            }
            return new List<List<Match>>(groups.Values);
        }

        static bool Intersects(Match a, Match b)
        {
            foreach (var c in a.Cells)
                if (b.Cells.Contains(c)) return true;
            return false;
        }

        static bool TryFindIntersection(List<Match> group, out Vector2Int cell)
        {
            foreach (var h in group)
                if (h.Axis == MatchAxis.Horizontal)
                    foreach (var v in group)
                        if (v.Axis == MatchAxis.Vertical)
                            foreach (var c in h.Cells)
                                if (v.Cells.Contains(c)) { cell = c; return true; }
            cell = default;
            return false;
        }

        // ---------- Etki alanları ----------

        /// <summary>Tek bir güçlendiricinin tetiklendiğinde temizlediği hücreler (kendisi dahil).</summary>
        public static HashSet<Vector2Int> EffectArea(Board board, Vector2Int p)
        {
            var area = new HashSet<Vector2Int> { p };
            switch (board.GetSpecial(p))
            {
                case SpecialKind.KnifeHorizontal:
                    AddRows(board, area, p.y, 0);
                    break;
                case SpecialKind.KnifeVertical:
                    AddColumns(board, area, p.x, 0);
                    break;
                case SpecialKind.Pot:
                    AddSquare(board, area, p, 1);
                    break;
                case SpecialKind.Hat:
                    // Zincirleme tetiklenen şapka: tahtadaki en yaygın malzemeyi toplar
                    AddAllOfType(board, area, MostCommonType(board));
                    break;
            }
            return area;
        }

        /// <summary>
        /// İki güçlendiricinin takas kombosu (Şapka hariç). Merkez = oyuncunun taşı bıraktığı hücre.
        /// Bıçak+Bıçak: artı (satır+sütun). Bıçak+Tencere: 3 satır + 3 sütun. Tencere+Tencere: 5×5.
        /// </summary>
        public static HashSet<Vector2Int> ComboArea(Board board, SpecialKind a, SpecialKind b, Vector2Int center)
        {
            var area = new HashSet<Vector2Int> { center };
            if (a.IsKnife() && b.IsKnife())
            {
                AddRows(board, area, center.y, 0);
                AddColumns(board, area, center.x, 0);
            }
            else if ((a.IsKnife() && b == SpecialKind.Pot) || (a == SpecialKind.Pot && b.IsKnife()))
            {
                AddRows(board, area, center.y, 1);
                AddColumns(board, area, center.x, 1);
            }
            else if (a == SpecialKind.Pot && b == SpecialKind.Pot)
            {
                AddSquare(board, area, center, 2);
            }
            return area;
        }

        /// <summary>
        /// Başlangıç hücrelerini, içlerindeki güçlendiricileri zincirleme tetikleyerek genişletir.
        /// Korunan hücreler (yeni doğacak güçlendiriciler) asla eklenmez. activated: zaten
        /// tetiklenmiş sayılan hücreler (kombo taşları); yeni tetiklenenler de buna eklenir.
        /// Tetiklenme sırasını döner.
        /// </summary>
        public static List<Vector2Int> Expand(Board board, HashSet<Vector2Int> cells,
            HashSet<Vector2Int> protectedCells, HashSet<Vector2Int> activated)
        {
            var order = new List<Vector2Int>();
            cells.ExceptWith(protectedCells);

            var queue = new Queue<Vector2Int>();
            foreach (var c in cells)
                if (board.GetSpecial(c) != SpecialKind.None && !activated.Contains(c))
                    queue.Enqueue(c);

            while (queue.Count > 0)
            {
                var p = queue.Dequeue();
                if (!activated.Add(p)) continue;
                order.Add(p);
                foreach (var c in EffectArea(board, p))
                {
                    if (protectedCells.Contains(c)) continue;
                    if (cells.Add(c) && board.GetSpecial(c) != SpecialKind.None && !activated.Contains(c))
                        queue.Enqueue(c);
                }
            }
            return order;
        }

        // ---------- Yardımcılar ----------

        public static int MostCommonType(Board board)
        {
            var counts = new Dictionary<int, int>();
            int best = -1, bestCount = 0;
            foreach (var c in board.AllCells())
            {
                int t = board[c];
                if (t < 0 || board.IsMoldy(c)) continue;
                counts.TryGetValue(t, out int n);
                counts[t] = ++n;
                if (n > bestCount) { best = t; bestCount = n; }
            }
            return best;
        }

        public static void AddAllOfType(Board board, HashSet<Vector2Int> area, int type)
        {
            if (type < 0) return;
            foreach (var c in board.AllCells())
                if (board[c] == type) area.Add(c);
        }

        static void AddRows(Board board, HashSet<Vector2Int> area, int centerY, int radius)
        {
            for (int y = centerY - radius; y <= centerY + radius; y++)
                if (y >= 0 && y < board.Height)
                    for (int x = 0; x < board.Width; x++)
                        area.Add(new Vector2Int(x, y));
        }

        static void AddColumns(Board board, HashSet<Vector2Int> area, int centerX, int radius)
        {
            for (int x = centerX - radius; x <= centerX + radius; x++)
                if (x >= 0 && x < board.Width)
                    for (int y = 0; y < board.Height; y++)
                        area.Add(new Vector2Int(x, y));
        }

        static void AddSquare(Board board, HashSet<Vector2Int> area, Vector2Int center, int radius)
        {
            for (int dx = -radius; dx <= radius; dx++)
                for (int dy = -radius; dy <= radius; dy++)
                {
                    var c = new Vector2Int(center.x + dx, center.y + dy);
                    if (board.IsInside(c)) area.Add(c);
                }
        }
    }
}
