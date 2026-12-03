using System.Collections.Generic;
using UnityEngine;

namespace DunyaMutfagi.Core
{
    public enum MatchAxis { Horizontal, Vertical }

    /// <summary>Tek bir yatay veya dikey 3+ dizi. Güçlendirici tespiti (Adım 5) bu dizileri kullanacak.</summary>
    public class Match
    {
        public int Type;
        public MatchAxis Axis;
        public List<Vector2Int> Cells = new List<Vector2Int>();
        public int Length => Cells.Count;
    }

    public static class MatchFinder
    {
        public const int MinLength = 3;

        /// <summary>Tahtadaki tüm yatay ve dikey 3+ dizileri bulur.</summary>
        public static List<Match> FindAll(Board board)
        {
            var result = new List<Match>();

            for (int y = 0; y < board.Height; y++)
                ScanLine(board, result, MatchAxis.Horizontal, board.Width, i => new Vector2Int(i, y));

            for (int x = 0; x < board.Width; x++)
                ScanLine(board, result, MatchAxis.Vertical, board.Height, i => new Vector2Int(x, i));

            return result;
        }

        static void ScanLine(Board board, List<Match> result, MatchAxis axis, int length, System.Func<int, Vector2Int> at)
        {
            int runStart = 0;
            for (int i = 1; i <= length; i++)
            {
                bool continues = i < length
                    && board.MatchType(at(i)) >= 0
                    && board.MatchType(at(i)) == board.MatchType(at(runStart));
                if (continues) continue;

                int runLength = i - runStart;
                int type = board.MatchType(at(runStart));
                if (runLength >= MinLength && type >= 0)
                {
                    var match = new Match { Type = type, Axis = axis };
                    for (int k = runStart; k < i; k++) match.Cells.Add(at(k));
                    result.Add(match);
                }
                runStart = i;
            }
        }

        /// <summary>Verilen hücre bir 3+ dizinin parçası mı? (Hızlı yerel kontrol.)</summary>
        public static bool HasMatchAt(Board board, Vector2Int p)
        {
            int type = board.MatchType(p);
            if (type < 0) return false;
            return CountDir(board, p, Vector2Int.left, type) + CountDir(board, p, Vector2Int.right, type) + 1 >= MinLength
                || CountDir(board, p, Vector2Int.down, type) + CountDir(board, p, Vector2Int.up, type) + 1 >= MinLength;
        }

        static int CountDir(Board board, Vector2Int p, Vector2Int dir, int type)
        {
            int count = 0;
            var q = p + dir;
            while (board.IsInside(q) && board.MatchType(q) == type)
            {
                count++;
                q += dir;
            }
            return count;
        }

        /// <summary>Eşleşmelerin kapsadığı benzersiz hücreler (T/L kesişimleri bir kez sayılır).</summary>
        public static HashSet<Vector2Int> CollectCells(List<Match> matches)
        {
            var set = new HashSet<Vector2Int>();
            foreach (var m in matches)
                foreach (var c in m.Cells)
                    set.Add(c);
            return set;
        }
    }
}
