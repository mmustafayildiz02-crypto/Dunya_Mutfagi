using System.Collections.Generic;
using UnityEngine;

namespace DunyaMutfagi.Core
{
    /// <summary>
    /// Saf mantıksal Match-3 ızgarası (görselden bağımsız). Her hücre bir malzeme tipi indeksi
    /// ve bir güçlendirici türü tutar. (0,0) sol alt köşedir; y yukarı doğru artar, yerçekimi -y yönündedir.
    /// </summary>
    public class Board
    {
        public const int Empty = -1;
        /// <summary>Rengi olmayan hücre (Aşçı Şapkası). Hiçbir şeyle eşleşmez.</summary>
        public const int NoColor = -2;

        /// <summary>Eşleşme taramasında küflü hücrenin tipi: hiçbir şeyle eşleşmez.</summary>
        public const int Blocked = -3;

        readonly int[,] cells;
        readonly SpecialKind[,] specials;
        readonly bool[,] mold;

        public int Width { get; }
        public int Height { get; }

        public Board(int width, int height)
        {
            Width = width;
            Height = height;
            cells = new int[width, height];
            specials = new SpecialKind[width, height];
            mold = new bool[width, height];
            Clear();
        }

        // ---------- Küf (bkz. MoldRules) ----------

        /// <summary>Hücredeki taş küflü mü? Küflü taş kaydırılamaz ve eşleşmeye katılmaz; taşla birlikte düşer.</summary>
        public bool IsMoldy(Vector2Int p) => mold[p.x, p.y];
        public void SetMold(Vector2Int p, bool value) => mold[p.x, p.y] = value;

        public int MoldCount
        {
            get
            {
                int n = 0;
                foreach (var m in mold) if (m) n++;
                return n;
            }
        }

        /// <summary>Eşleşme için hücrenin tipi: küflüyse Blocked, değilse taşın tipi.</summary>
        public int MatchType(Vector2Int p) => mold[p.x, p.y] ? Blocked : cells[p.x, p.y];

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

        public SpecialKind GetSpecial(Vector2Int p) => specials[p.x, p.y];
        public void SetSpecial(Vector2Int p, SpecialKind kind) => specials[p.x, p.y] = kind;

        /// <summary>Hücreyi boşaltır (tip, güçlendirici ve küf).</summary>
        public void ClearCell(Vector2Int p)
        {
            cells[p.x, p.y] = Empty;
            specials[p.x, p.y] = SpecialKind.None;
            mold[p.x, p.y] = false;
        }

        public bool IsInside(Vector2Int p) => p.x >= 0 && p.y >= 0 && p.x < Width && p.y < Height;

        public IEnumerable<Vector2Int> AllCells()
        {
            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Height; y++)
                    yield return new Vector2Int(x, y);
        }

        public void Clear()
        {
            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Height; y++)
                {
                    cells[x, y] = Empty;
                    specials[x, y] = SpecialKind.None;
                    mold[x, y] = false;
                }
        }

        public void Swap(Vector2Int a, Vector2Int b)
        {
            (cells[a.x, a.y], cells[b.x, b.y]) = (cells[b.x, b.y], cells[a.x, a.y]);
            (specials[a.x, a.y], specials[b.x, b.y]) = (specials[b.x, b.y], specials[a.x, a.y]);
            (mold[a.x, a.y], mold[b.x, b.y]) = (mold[b.x, b.y], mold[a.x, a.y]);
        }

        /// <summary>
        /// Tahtayı, hazır hiçbir 3'lü eşleşme olmayacak şekilde rastgele doldurur (güçlendiriciler silinir).
        /// Küf yerinde kalır (karıştırmada küflü hücreler korunur); küflü taşların tipi de yeniden seçilir.
        /// </summary>
        public void FillWithoutMatches(int typeCount, System.Random rng)
        {
            var candidates = new List<int>(typeCount);
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    specials[x, y] = SpecialKind.None;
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
                        specials[x, write] = specials[x, y];
                        mold[x, write] = mold[x, y];
                        cells[x, y] = Empty;
                        specials[x, y] = SpecialKind.None;
                        mold[x, y] = false;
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
                    specials[x, y] = SpecialKind.None;
                    filled.Add(new Vector2Int(x, y));
                }
            }
            return filled;
        }

        /// <summary>
        /// İki komşu hücrenin takası geçerli bir hamle mi? (Eşleşme oluşturur, Şapka içerir
        /// ya da iki güçlendiriciyi birleştirir.)
        /// </summary>
        public bool IsValidSwap(Vector2Int a, Vector2Int b)
        {
            if (!IsInside(a) || !IsInside(b)) return false;
            if (IsMoldy(a) || IsMoldy(b)) return false;
            var sa = GetSpecial(a);
            var sb = GetSpecial(b);
            if (sa == SpecialKind.Hat || sb == SpecialKind.Hat) return true;
            if (sa != SpecialKind.None && sb != SpecialKind.None) return true;

            Swap(a, b);
            bool result = MatchFinder.HasMatchAt(this, a) || MatchFinder.HasMatchAt(this, b);
            Swap(a, b);
            return result;
        }

        /// <summary>Oyuncunun yapabileceği en az bir geçerli takas var mı?</summary>
        public bool HasPossibleMove()
        {
            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    var a = new Vector2Int(x, y);
                    if (IsValidSwap(a, a + Vector2Int.right)) return true;
                    if (IsValidSwap(a, a + Vector2Int.up)) return true;
                }
            }
            return false;
        }
    }
}
