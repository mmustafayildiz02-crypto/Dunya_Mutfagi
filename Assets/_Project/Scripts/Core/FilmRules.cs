using System.Collections.Generic;
using UnityEngine;

namespace DunyaMutfagi.Core
{
    /// <summary>
    /// Streç film engeli kuralları (saf mantık; BoardController ve denge simülatörü ortak kullanır):
    /// - Filmli taş kaydırılamaz ama eşleşmeye katılır; taşla birlikte düşer.
    /// - Eşleşmeye ya da bir güçlendiricinin etki alanına girerse film yırtılır; taş patlamaz, normale döner
    ///   (malzeme hedefine sayılmaz).
    /// - Filmli taş güçlendirici taşımaz; güçlendirici filmli hücrede doğarsa film yırtılır.
    /// - Yerleşim sabit desendir (CellPattern); ayrı bir hedefi yoktur.
    /// </summary>
    public static class FilmRules
    {
        /// <summary>Deseni tahtaya uygular (önceki filmler silinir; küflü taşa ve buza film konmaz). Filmli hücre sayısını döner.</summary>
        public static int Apply(Board board, CellPattern pattern)
        {
            foreach (var p in board.AllCells()) board.SetFilm(p, false);
            int n = 0;
            foreach (var p in CellPatterns.Cells(pattern, board.Width, board.Height))
            {
                if (board.IsMoldy(p) || board.IsIce(p) || board.IsPot(p)) continue;
                board.SetFilm(p, true);
                board.SetSpecial(p, SpecialKind.None);
                n++;
            }
            return n;
        }

        /// <summary>
        /// Patlatılacak hücrelerden filmli olanları çıkarır ve filmlerini yırtar (taş yerinde kalır).
        /// Yırtılan hücreleri döner.
        /// </summary>
        public static List<Vector2Int> ExtractAndTear(Board board, HashSet<Vector2Int> cells)
        {
            var torn = new List<Vector2Int>();
            foreach (var c in cells)
                if (board.IsInside(c) && board.IsFilmed(c)) torn.Add(c);
            foreach (var c in torn)
            {
                cells.Remove(c);
                board.SetFilm(c, false);
            }
            return torn;
        }

        /// <summary>Güçlendiricinin doğacağı hücre filmliyse filmi yırtar. Yırtıldıysa true.</summary>
        public static bool TearAt(Board board, Vector2Int p)
        {
            if (!board.IsInside(p) || !board.IsFilmed(p)) return false;
            board.SetFilm(p, false);
            return true;
        }

        /// <summary>Güçlendirici konabilecek (filmsiz, küfsüz, buz olmayan) hücre mi?</summary>
        public static bool IsFree(Board board, Vector2Int p) => !board.IsMoldy(p) && !board.IsFilmed(p) && !board.IsIce(p) && !board.IsPot(p);
    }
}
