using System.Collections.Generic;
using UnityEngine;

namespace DunyaMutfagi.Core
{
    /// <summary>Engellerin (kirli tezgâh, streç film, buz, tencere) seviye başındaki sabit yerleşim deseni.</summary>
    public enum CellPattern
    {
        None,
        /// <summary>Ortada 2 satır × 4 sütun (8×8'de 8 hücre).</summary>
        CenterStrip,
        /// <summary>Ortada 4 × 4 blok (8×8'de 16 hücre).</summary>
        CenterBlock,
        /// <summary>En alttaki 2 satır boyunca (8×8'de 16 hücre).</summary>
        BottomStrip,
        /// <summary>Dört köşede 2 × 2 (8×8'de 16 hücre).</summary>
        Corners,
        /// <summary>Orta satırda birbirinden uzak 2 tek hücre (8×8'de (2,4) ve (5,4)).</summary>
        Pair,
        /// <summary>Ortanın çevresinde birbirinden uzak 4 tek hücre (8×8'de (2,2), (5,2), (2,5), (5,5)).</summary>
        Quad,
    }

    public static class CellPatterns
    {
        /// <summary>Desenin verilen tahta boyutundaki hücreleri.</summary>
        public static List<Vector2Int> Cells(CellPattern pattern, int width, int height)
        {
            var list = new List<Vector2Int>();
            switch (pattern)
            {
                case CellPattern.CenterStrip:
                    AddRect(list, width, height, width / 2 - 2, height / 2 - 1, 4, 2);
                    break;
                case CellPattern.CenterBlock:
                    AddRect(list, width, height, width / 2 - 2, height / 2 - 2, 4, 4);
                    break;
                case CellPattern.BottomStrip:
                    AddRect(list, width, height, 0, 0, width, 2);
                    break;
                case CellPattern.Corners:
                    AddRect(list, width, height, 0, 0, 2, 2);
                    AddRect(list, width, height, width - 2, 0, 2, 2);
                    AddRect(list, width, height, 0, height - 2, 2, 2);
                    AddRect(list, width, height, width - 2, height - 2, 2, 2);
                    break;
                case CellPattern.Pair:
                    AddRect(list, width, height, width / 2 - 2, height / 2, 1, 1);
                    AddRect(list, width, height, width / 2 + 1, height / 2, 1, 1);
                    break;
                case CellPattern.Quad:
                    AddRect(list, width, height, width / 2 - 2, height / 2 - 2, 1, 1);
                    AddRect(list, width, height, width / 2 + 1, height / 2 - 2, 1, 1);
                    AddRect(list, width, height, width / 2 - 2, height / 2 + 1, 1, 1);
                    AddRect(list, width, height, width / 2 + 1, height / 2 + 1, 1, 1);
                    break;
            }
            return list;
        }

        static void AddRect(List<Vector2Int> list, int width, int height, int x0, int y0, int w, int h)
        {
            for (int x = x0; x < x0 + w; x++)
                for (int y = y0; y < y0 + h; y++)
                {
                    var p = new Vector2Int(x, y);
                    if (x >= 0 && y >= 0 && x < width && y < height && !list.Contains(p)) list.Add(p);
                }
        }
    }
}
