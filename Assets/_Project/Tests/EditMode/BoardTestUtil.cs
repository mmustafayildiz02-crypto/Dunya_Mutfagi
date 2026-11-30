using DunyaMutfagi.Core;
using UnityEngine;

namespace DunyaMutfagi.Tests
{
    static class BoardTestUtil
    {
        /// <summary>Hiç hazır eşleşmesi olmayan 8×8 tahta: tip = (x + 2y) % 4.</summary>
        public static Board NoMatchBoard()
        {
            var b = new Board(8, 8);
            for (int x = 0; x < 8; x++)
                for (int y = 0; y < 8; y++)
                    b[x, y] = (x + 2 * y) % 4;
            return b;
        }

        public static void PutHat(Board b, Vector2Int p)
        {
            b[p] = Board.NoColor;
            b.SetSpecial(p, SpecialKind.Hat);
        }
    }
}
