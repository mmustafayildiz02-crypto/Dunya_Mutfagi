using System.Collections.Generic;
using UnityEngine;

namespace DunyaMutfagi.Core
{
    /// <summary>
    /// Saf mantıksal Match-3 ızgarası (görselden bağımsız). Her hücre bir malzeme tipi indeksi tutar.
    /// (0,0) sol alt köşedir; y yukarı doğru artar, yerçekimi -y yönündedir.
    /// </summary>
    public class Board
    {
        public const int Empty = -1;

        readonly int[,] cells;

        public int Width { get; }
        public int Height { get; }

        public Board(int width, int height)
        {
            Width = width;
            Height = height;
            cells = new int[width, height];
            Clear();
        }

        public int this[int x, int y]
        {
            get => cells[x, y];
            set => cells[x, y] = value;
        }

        public int this[Vector2Int p]
        {
            get => cells[p.x, p.y];
            set => cells[p.x, p.y] = value;
        }

        public bool IsInside(Vector2Int p) => p.x >= 0 && p.y >= 0 && p.x < Width && p.y < Height;

        public void Clear()
        {
            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Height; y++)
                    cells[x, y] = Empty;
        }

        public void Swap(Vector2Int a, Vector2Int b)
        {
            (cells[a.x, a.y], cells[b.x, b.y]) = (cells[b.x, b.y], cells[a.x, a.y]);
        }

        /// <summary>Tahtayı, hazır hiçbir 3'lü eşleşme olmayacak şekilde rastgele doldurur.</summary>
        public void FillWithoutMatches(int typeCount, System.Random rng)
        {
            var candidates = new List<int>(typeCount);
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    candidates.Clear();
                    for (int t = 0; t < typeCount; t++)
                    {
                        bool makesRow = x >= 2 && cells[x - 1, y] == t && cells[x - 2, y] == t;
                        bool makesCol = y >= 2 && cells[x, y - 1] == t && cells[x, y - 2] == t;
                        if (!makesRow && !makesCol) candidates.Add(t);
                    }
                    cells[x, y] = candidates.Count > 0
                        ? candidates[rng.Next(candidates.Count)]
                        : rng.Next(typeCount);
                }
            }
        }

        /// <summary>
        /// Boşlukları kapatmak için taşları aşağı kaydırır.
        /// Taşınan her hücre için (nereden, nereye) çiftini döner.
        /// </summary>
        public List<(Vector2Int from, Vector2Int to)> Collapse()
        {
            var moves = new List<(Vector2Int, Vector2Int)>();
            for (int x = 0; x < Width; x++)
            {
                int write = 0;
                for (int y = 0; y < Height; y++)
                {
                    if (cells[x, y] == Empty) continue;
                    if (y != write)
                    {
                        cells[x, write] = cells[x, y];
                        cells[x, y] = Empty;
                        moves.Add((new Vector2Int(x, y), new Vector2Int(x, write)));
                    }
                    write++;
                }
            }
            return moves;
        }

        /// <summary>Boş hücreleri rastgele tiplerle doldurur ve doldurulan hücreleri döner.</summary>
        public List<Vector2Int> Refill(int typeCount, System.Random rng)
        {
            var filled = new List<Vector2Int>();
            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    if (cells[x, y] != Empty) continue;
                    cells[x, y] = rng.Next(typeCount);
                    filled.Add(new Vector2Int(x, y));
                }
            }
            return filled;
        }

        /// <summary>Oyuncunun yapabileceği en az bir geçerli takas var mı?</summary>
        public bool HasPossibleMove()
        {
            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    var a = new Vector2Int(x, y);
                    if (TrySwapCreatesMatch(a, a + Vector2Int.right)) return true;
                    if (TrySwapCreatesMatch(a, a + Vector2Int.up)) return true;
                }
            }
            return false;
        }

        bool TrySwapCreatesMatch(Vector2Int a, Vector2Int b)
        {
            if (!IsInside(b)) return false;
            Swap(a, b);
            bool result = MatchFinder.HasMatchAt(this, a) || MatchFinder.HasMatchAt(this, b);
            Swap(a, b);
            return result;
        }
    }
}
