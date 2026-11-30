using System;
using System.Collections;
using System.Collections.Generic;
using DunyaMutfagi.Data;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DunyaMutfagi.Core
{
    /// <summary>
    /// Mantıksal Board ile sahnedeki Tile görsellerini yönetir: kaydırarak takas,
    /// geçersiz hamlede geri alma, patlatma, düşürme, yeniden doldurma ve zincirleme (cascade).
    /// Tahta, bu objenin yerel XY düzleminde kurulur (kamera -Z tarafından bakar).
    /// </summary>
    public class BoardController : MonoBehaviour
    {
        [SerializeField] LevelData level;
        [SerializeField] Camera inputCamera;
        [SerializeField] float cellSize = 1f;
        [Tooltip("Taşların altındaki blob gölge materyali (boşsa gölge yok).")]
        [SerializeField] Material shadowMaterial;

        [Header("Animasyon")]
        [SerializeField] float swapDuration = 0.15f;
        [SerializeField] float popDuration = 0.2f;
        [SerializeField] float fallSpeed = 14f;
        [SerializeField] float appearDuration = 0.2f;

        [Header("Rastgelelik")]
        [Tooltip("0 = her oyunda farklı tahta. Test için sabit bir sayı verilebilir.")]
        [SerializeField] int randomSeed;

        /// <summary>Taşlar patlatılıp toplandığında (malzeme, adet). Hedef sistemi (Adım 6) bunu dinleyecek.</summary>
        public event Action<IngredientData, int> IngredientsCollected;

        /// <summary>Geçerli bir takas yapıldığında (hamle harcandı).</summary>
        public event Action MoveUsed;

        /// <summary>Tüm zincirleme patlamalar bitip tahta durulduğunda.</summary>
        public event Action BoardSettled;

        public LevelData Level => level;
        public Board Board { get; private set; }
        public bool IsBusy { get; private set; }
        public bool InputEnabled { get; set; } = true;

        Tile[,] tiles;
        System.Random rng;
        Vector2Int? dragStart;
        Vector2 dragStartScreen;

        int TypeCount => level.ingredients.Count;

        void Start()
        {
            if (inputCamera == null) inputCamera = Camera.main;
            if (level == null || level.ingredients.Count < 3)
            {
                Debug.LogError("BoardController: LevelData atanmamış ya da 3'ten az malzeme içeriyor.", this);
                enabled = false;
                return;
            }
            rng = randomSeed == 0 ? new System.Random() : new System.Random(randomSeed);
            BuildBoard();
        }

        // ---------- Kurulum ----------

        void BuildBoard()
        {
            Board = new Board(level.width, level.height);
            tiles = new Tile[level.width, level.height];
            do { Board.FillWithoutMatches(TypeCount, rng); } while (!Board.HasPossibleMove());

            for (int x = 0; x < Board.Width; x++)
                for (int y = 0; y < Board.Height; y++)
                {
                    var p = new Vector2Int(x, y);
                    var tile = SpawnTile(p, GridToLocal(p));
                    StartCoroutine(tile.Appear(appearDuration));
                }
        }

        Tile SpawnTile(Vector2Int gridPos, Vector3 localPosition)
        {
            int type = Board[gridPos];
            var go = new GameObject();
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPosition;
            var tile = go.AddComponent<Tile>();
            tile.Init(level.ingredients[type], type, gridPos, shadowMaterial);
            tiles[gridPos.x, gridPos.y] = tile;
            return tile;
        }

        public Vector3 GridToLocal(Vector2Int p) => new Vector3(
            (p.x - (Board.Width - 1) * 0.5f) * cellSize,
            (p.y - (Board.Height - 1) * 0.5f) * cellSize,
            0f);

        public Vector3 GridToWorld(Vector2Int p) => transform.TransformPoint(GridToLocal(p));

        // ---------- Girdi ----------

        void Update()
        {
            var pointer = Pointer.current;
            if (pointer == null || Board == null) return;

            if (pointer.press.wasPressedThisFrame)
            {
                dragStart = null;
                if (InputEnabled && !IsBusy && ScreenToGrid(pointer.position.ReadValue(), out var cell))
                {
                    dragStart = cell;
                    dragStartScreen = pointer.position.ReadValue();
                }
            }
            else if (pointer.press.wasReleasedThisFrame)
            {
                dragStart = null;
            }
            else if (pointer.press.isPressed && dragStart.HasValue)
            {
                Vector2 delta = pointer.position.ReadValue() - dragStartScreen;
                if (delta.magnitude >= CellScreenSize() * 0.35f)
                {
                    Vector2Int dir = Mathf.Abs(delta.x) > Mathf.Abs(delta.y)
                        ? new Vector2Int(Math.Sign(delta.x), 0)
                        : new Vector2Int(0, Math.Sign(delta.y));
                    var a = dragStart.Value;
                    var b = a + dir;
                    dragStart = null;
                    if (Board.IsInside(b) && InputEnabled && !IsBusy)
                        StartCoroutine(SwapRoutine(a, b));
                }
            }
        }

        bool ScreenToGrid(Vector2 screenPos, out Vector2Int cell)
        {
            cell = default;
            var ray = inputCamera.ScreenPointToRay(screenPos);
            var plane = new Plane(-transform.forward, transform.position);
            if (!plane.Raycast(ray, out float dist)) return false;

            Vector3 local = transform.InverseTransformPoint(ray.GetPoint(dist));
            cell = new Vector2Int(
                Mathf.RoundToInt(local.x / cellSize + (Board.Width - 1) * 0.5f),
                Mathf.RoundToInt(local.y / cellSize + (Board.Height - 1) * 0.5f));
            return Board.IsInside(cell);
        }

        float CellScreenSize()
        {
            Vector3 a = inputCamera.WorldToScreenPoint(GridToWorld(Vector2Int.zero));
            Vector3 b = inputCamera.WorldToScreenPoint(GridToWorld(Vector2Int.right));
            return Mathf.Max(10f, Vector2.Distance(a, b));
        }

        // ---------- Oyun akışı ----------

        IEnumerator SwapRoutine(Vector2Int a, Vector2Int b)
        {
            IsBusy = true;

            SwapCells(a, b);
            yield return AnimateSwap(a, b);

            var matches = MatchFinder.FindAll(Board);
            if (matches.Count == 0)
            {
                // Geçersiz hamle: geri al
                SwapCells(a, b);
                yield return AnimateSwap(a, b);
            }
            else
            {
                MoveUsed?.Invoke();
                yield return ResolveCascade(matches);
            }

            IsBusy = false;
        }

        void SwapCells(Vector2Int a, Vector2Int b)
        {
            Board.Swap(a, b);
            (tiles[a.x, a.y], tiles[b.x, b.y]) = (tiles[b.x, b.y], tiles[a.x, a.y]);
            tiles[a.x, a.y].GridPos = a;
            tiles[b.x, b.y].GridPos = b;
        }

        IEnumerator AnimateSwap(Vector2Int a, Vector2Int b)
        {
            yield return WaitAll(new[]
            {
                tiles[a.x, a.y].MoveTo(GridToLocal(a), swapDuration),
                tiles[b.x, b.y].MoveTo(GridToLocal(b), swapDuration),
            });
        }

        IEnumerator ResolveCascade(List<Match> matches)
        {
            while (matches.Count > 0)
            {
                // 1) Patlat
                var counts = new Dictionary<IngredientData, int>();
                var pops = new List<IEnumerator>();
                foreach (var c in MatchFinder.CollectCells(matches))
                {
                    var tile = tiles[c.x, c.y];
                    counts.TryGetValue(tile.Ingredient, out int n);
                    counts[tile.Ingredient] = n + 1;
                    pops.Add(tile.Pop(popDuration));
                    tiles[c.x, c.y] = null;
                    Board[c] = Board.Empty;
                }
                yield return WaitAll(pops);

                foreach (var kv in counts)
                    IngredientsCollected?.Invoke(kv.Key, kv.Value);

                // 2) Düşür
                var falls = new List<IEnumerator>();
                foreach (var (from, to) in Board.Collapse())
                {
                    var tile = tiles[from.x, from.y];
                    tiles[to.x, to.y] = tile;
                    tiles[from.x, from.y] = null;
                    tile.GridPos = to;
                    falls.Add(tile.FallTo(GridToLocal(to), fallSpeed));
                }

                // 3) Yeniden doldur: yeni taşlar tahtanın üstünden düşer
                var emptiesPerColumn = new int[Board.Width];
                for (int x = 0; x < Board.Width; x++)
                    for (int y = 0; y < Board.Height; y++)
                        if (Board[x, y] == Board.Empty) emptiesPerColumn[x]++;

                foreach (var p in Board.Refill(TypeCount, rng))
                {
                    var spawnAt = GridToLocal(new Vector2Int(p.x, p.y + emptiesPerColumn[p.x]));
                    var tile = SpawnTile(p, spawnAt);
                    falls.Add(tile.FallTo(GridToLocal(p), fallSpeed));
                }
                yield return WaitAll(falls);

                matches = MatchFinder.FindAll(Board);
            }

            if (!Board.HasPossibleMove())
                yield return Reshuffle();

            BoardSettled?.Invoke();
        }

        IEnumerator Reshuffle()
        {
            var pops = new List<IEnumerator>();
            foreach (var tile in tiles)
                if (tile != null) pops.Add(tile.Pop(popDuration));
            yield return WaitAll(pops);

            BuildBoard();
            yield return new WaitForSeconds(appearDuration);
        }

        // ---------- Yardımcı ----------

        /// <summary>Birden fazla coroutine'i paralel çalıştırır ve hepsinin bitmesini bekler.</summary>
        IEnumerator WaitAll(IEnumerable<IEnumerator> routines)
        {
            int running = 0;
            foreach (var r in routines)
            {
                running++;
                StartCoroutine(Track(r, () => running--));
            }
            while (running > 0) yield return null;
        }

        static IEnumerator Track(IEnumerator routine, Action onDone)
        {
            yield return routine;
            onDone();
        }
    }
}
