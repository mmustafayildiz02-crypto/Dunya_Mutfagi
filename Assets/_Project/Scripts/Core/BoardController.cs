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
    /// geçersiz hamlede geri alma, patlatma, güçlendiriciler ve kombolar, düşürme,
    /// yeniden doldurma ve zincirleme (cascade).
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
        [Tooltip("Güçlendirici patlamasında merkezden uzaklaştıkça eklenen gecikme (sn/hücre).")]
        [SerializeField] float blastDelayPerCell = 0.03f;
        [Tooltip("Kazanma bonusunda her hamlenin güçlendiriciye dönüşme aralığı (sn).")]
        [SerializeField] float bonusConvertInterval = 0.12f;

        [Header("Rastgelelik")]
        [Tooltip("0 = her oyunda farklı tahta. Test için sabit bir sayı verilebilir.")]
        [SerializeField] int randomSeed;

        /// <summary>Taşlar patlatılıp toplandığında (malzeme, adet). Hedef sistemi (Adım 6) bunu dinleyecek.</summary>
        public event Action<IngredientData, int> IngredientsCollected;

        /// <summary>
        /// Tek bir taş patlatıldığında (malzeme, dünya konumu, patlama gecikmesi).
        /// Tabağa uçan parçalar (Adım 7) bunu dinler. Şapka için malzeme null'dır.
        /// </summary>
        public event Action<IngredientData, Vector3, float> TileCollected;

        /// <summary>Oyuncu bir takas başlattığında (geçerli ya da değil). Ses/efekt için.</summary>
        public event Action SwapStarted;

        /// <summary>Geçersiz takas geri alındığında.</summary>
        public event Action SwapRejected;

        /// <summary>Bir temizleme dalgası başladığında; parametre zincirdeki sırası (0 = ilk). Ses perdesi için.</summary>
        public event Action<int> CellsCleared;

        /// <summary>İki güçlendirici (ya da Şapka) takasla birleştirildiğinde (birleşme hücresi).</summary>
        public event Action<Vector2Int> ComboTriggered;

        /// <summary>Geçerli bir takas yapıldığında (hamle harcandı).</summary>
        public event Action MoveUsed;

        /// <summary>Bir güçlendirici oluştuğunda (hücre, tür).</summary>
        public event Action<Vector2Int, SpecialKind> SpecialCreated;

        /// <summary>Bir güçlendirici tetiklendiğinde (hücre, tür). Efektler (buhar, kesme izi) bunu dinleyecek.</summary>
        public event Action<Vector2Int, SpecialKind> SpecialActivated;

        /// <summary>Tüm zincirleme patlamalar bitip tahta durulduğunda.</summary>
        public event Action BoardSettled;

        /// <summary>Bir taşın küfü temizlendiğinde (hücre). Efekt/ses için.</summary>
        public event Action<Vector2Int> MoldCleaned;

        /// <summary>Küf bir taşa yayıldığında (hücre). Efekt/ses için.</summary>
        public event Action<Vector2Int> MoldSpread;

        /// <summary>Bir hücrenin zeminindeki leke temizlendiğinde (hücre). Hedef sayacı, efekt ve ses için.</summary>
        public event Action<Vector2Int> DirtCleaned;

        /// <summary>Bir taşın streç filmi yırtıldığında (hücre). Efekt/ses için.</summary>
        public event Action<Vector2Int> FilmTorn;

        /// <summary>Bir buz bloğu çatladığında (hücre, kalan kat). 0 kat = kırıldı; hedef sayacı, efekt ve ses için.</summary>
        public event Action<Vector2Int, int> IceCracked;

        /// <summary>Bir tencere ocaktan alındığında (hücre). Hedef sayacı, efekt ve ses için.</summary>
        public event Action<Vector2Int> PotRemoved;

        /// <summary>Bir tencere taştığında (hücre). Oyuncu PotRules.OverflowPenalty hamle kaybeder.</summary>
        public event Action<Vector2Int> PotOverflowed;

        [Header("Taşan tencere")]
        [Tooltip("Tencere taştıktan sonra oyuncunun görmesi için bekleme (sn).")]
        [SerializeField] float potOverflowPause = 0.6f;

        [Header("Kirli tezgâh")]
        [Tooltip("Lekenin hücreye göre boyutu.")]
        [SerializeField] float dirtStainSize = 1f;
        [Tooltip("Leke silinme animasyonu (sn).")]
        [SerializeField] float dirtWipeDuration = 0.3f;

        [Header("Küf")]
        [Tooltip("Küf yayıldıktan sonra oyuncunun görmesi için bekleme (sn).")]
        [SerializeField] float moldSpreadPause = 0.35f;

        /// <summary>Ana menüde seçilen seviye; yoksa Inspector'daki seviye.</summary>
        public LevelData Level => Flow.GameFlow.SelectedLevel != null ? Flow.GameFlow.SelectedLevel : level;
        public Board Board { get; private set; }
        public bool IsBusy { get; private set; }
        public bool InputEnabled { get; set; } = true;

        /// <summary>Verilirse yalnızca bu filtrenin izin verdiği takaslar yapılabilir (ör. eğitim).</summary>
        public Func<Vector2Int, Vector2Int, bool> SwapFilter { get; set; }

        Tile[,] tiles;
        System.Random rng;
        int cascadeStep;
        Vector2Int? dragStart;
        Vector2 dragStartScreen;
        bool moldCleanedThisMove;
        int movesWithoutMoldCleaning;
        DirtStain[,] dirtStains;
        Material dirtMaterial;

        int TypeCount => Level.ingredients.Count;

        void Start()
        {
            if (inputCamera == null) inputCamera = Camera.main;
            if (Level == null || Level.ingredients.Count < 3)
            {
                Debug.LogError("BoardController: LevelData atanmamış ya da 3'ten az malzeme içeriyor.", this);
                enabled = false;
                return;
            }
            rng = randomSeed == 0 ? new System.Random() : new System.Random(randomSeed);
            BuildBoard();
            PlaceStartingBoosters(Flow.GameFlow.StartingBoosters);
            Flow.GameFlow.ConsumeStartingBoosters();
        }

        /// <summary>Satın alınmış başlangıç güçlendiricilerini rastgele normal taşların yerine koyar (GDD 6).</summary>
        void PlaceStartingBoosters(IReadOnlyList<SpecialKind> boosters)
        {
            if (boosters == null || boosters.Count == 0) return;
            var candidates = new List<Vector2Int>();
            foreach (var p in Board.AllCells())
                if (Board.GetSpecial(p) == SpecialKind.None && FilmRules.IsFree(Board, p)) candidates.Add(p);

            foreach (var kind in boosters)
            {
                if (candidates.Count == 0) break;
                int i = rng.Next(candidates.Count);
                var p = candidates[i];
                candidates.RemoveAt(i);
                var placed = kind.IsKnife()
                    ? (rng.Next(2) == 0 ? SpecialKind.KnifeHorizontal : SpecialKind.KnifeVertical)
                    : kind;
                if (placed == SpecialKind.Hat) Board[p] = Board.NoColor;
                Board.SetSpecial(p, placed);
                ReplaceTile(p);
            }
        }

        /// <summary>
        /// Kazanma bonusu (GDD 6): kalan her hamle rastgele bir taşı Bıçak ya da Tencereye çevirir,
        /// sonra hepsi zincirleme patlar. Her dönüşümde onMoveConverted çağrılır (hamle sayacı için).
        /// </summary>
        public IEnumerator PlayBonus(int movesLeft, Action onMoveConverted = null)
        {
            IsBusy = true;
            InputEnabled = false;
            cascadeStep = 0;

            var candidates = new List<Vector2Int>();
            foreach (var p in Board.AllCells())
                if (Board.GetSpecial(p) == SpecialKind.None && Board[p] >= 0 && FilmRules.IsFree(Board, p)) candidates.Add(p);

            var converted = new HashSet<Vector2Int>();
            for (int i = 0; i < movesLeft && candidates.Count > 0; i++)
            {
                int idx = rng.Next(candidates.Count);
                var p = candidates[idx];
                candidates.RemoveAt(idx);
                var roll = rng.Next(3);
                var kind = roll == 0 ? SpecialKind.Pot : roll == 1 ? SpecialKind.KnifeHorizontal : SpecialKind.KnifeVertical;
                Board.SetSpecial(p, kind);
                ReplaceTile(p);
                converted.Add(p);
                onMoveConverted?.Invoke();
                yield return new WaitForSeconds(bonusConvertInterval);
            }

            // Tahtada kalan diğer güçlendiriciler de patlasın
            foreach (var p in Board.AllCells())
                if (Board.GetSpecial(p) != SpecialKind.None) converted.Add(p);

            yield return new WaitForSeconds(appearDuration);
            if (converted.Count > 0)
            {
                yield return ClearRoutine(converted, new List<SpecialSpawn>(), new HashSet<Vector2Int>(), blastCenter: null);
                yield return ResolveCascade(null, null);
            }
            IsBusy = false;
        }

        // ---------- Kurulum ----------

        /// <param name="fresh">true: yeni tahta (küf baştan ekilir). false: karıştırma (küf yerinde kalır).</param>
        void BuildBoard(bool fresh = true)
        {
            if (fresh || Board == null)
            {
                Board = new Board(Level.width, Level.height);
                movesWithoutMoldCleaning = 0;
                if (Level.HasMold)
                {
                    Board.FillWithoutMatches(TypeCount, rng); // küf ekmek için taş tipleri gerekir
                    MoldRules.Seed(Board, Level.moldStart, rng);
                }
                DirtRules.Apply(Board, Level.dirtPattern);
                IceRules.Apply(Board, Level.icePattern, Level.iceLayers);
                PotRules.Apply(Board, Level.potPattern, Level.potTimer);
                FilmRules.Apply(Board, Level.filmPattern);
                SpawnDirtStains();
            }
            tiles = new Tile[Level.width, Level.height];
            MoldRules.FillPlayable(Board, TypeCount, rng);

            foreach (var p in Board.AllCells())
            {
                var tile = SpawnTile(p, GridToLocal(p));
                StartCoroutine(tile.Appear(appearDuration));
            }
        }

        /// <summary>Lekeli zemin hücrelerine leke görseli koyar (eskileri siler). Leke taşa değil zemine bağlıdır.</summary>
        void SpawnDirtStains()
        {
            if (dirtStains != null)
                foreach (var s in dirtStains)
                    if (s != null) Destroy(s.gameObject);
            dirtStains = new DirtStain[Board.Width, Board.Height];
            if (Board.DirtCount == 0) return;

            if (dirtMaterial == null) dirtMaterial = DirtStain.CreateMaterial(shadowMaterial);
            foreach (var p in Board.AllCells())
                if (Board.IsDirty(p))
                    dirtStains[p.x, p.y] = DirtStain.Create(transform, dirtMaterial, GridToLocal(p), Tile.SurfaceZ,
                        dirtStainSize * cellSize, p.x * 31 + p.y * 17);
        }

        void OnDestroy()
        {
            if (dirtMaterial != null) Destroy(dirtMaterial);
        }
        void OnFilmTorn(Vector2Int c)
        {
            tiles[c.x, c.y]?.SetFilm(false, animate: true);
            FilmTorn?.Invoke(c);
        }

        /// <summary>Patlayan hücrelerin altındaki lekeleri temizler.</summary>
        void CleanDirt(IEnumerable<Vector2Int> popped)
        {
            foreach (var c in DirtRules.Clean(Board, popped))
            {
                var stain = dirtStains?[c.x, c.y];
                if (stain != null) stain.Wipe(dirtWipeDuration);
                if (dirtStains != null) dirtStains[c.x, c.y] = null;
                DirtCleaned?.Invoke(c);
            }
        }

        /// <summary>Tahtayı yeni rastgele taşlarla baştan kurar (seviye tekrarı).</summary>
        public void ResetBoard()
        {
            StopAllCoroutines();
            foreach (var tile in GetComponentsInChildren<Tile>())
                Destroy(tile.gameObject);
            dragStart = null;
            IsBusy = false;
            InputEnabled = true;
            BuildBoard();
        }

        /// <summary>Board'daki hücre durumuna (tip + güçlendirici) göre görsel taş oluşturur.</summary>
        Tile SpawnTile(Vector2Int gridPos, Vector3 localPosition)
        {
            int type = Board[gridPos];
            var go = new GameObject();
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPosition;
            var tile = go.AddComponent<Tile>();
            if (type == Board.Ice)
            {
                tile.InitIce(gridPos, Board.IceLayers(gridPos), shadowMaterial);
                tiles[gridPos.x, gridPos.y] = tile;
                return tile;
            }
            if (type == Board.Pot)
            {
                tile.InitPot(gridPos, Board.PotTimer(gridPos), shadowMaterial);
                tiles[gridPos.x, gridPos.y] = tile;
                return tile;
            }
            var ingredient = type >= 0 ? Level.ingredients[type] : null;
            tile.Init(ingredient, type, Board.GetSpecial(gridPos), gridPos, shadowMaterial);
            if (Board.IsMoldy(gridPos)) tile.SetMold(true, animate: false);
            if (Board.IsFilmed(gridPos)) tile.SetFilm(true, animate: false);
            tiles[gridPos.x, gridPos.y] = tile;
            return tile;
        }

        /// <summary>Hücrenin görselini Board'daki yeni durumuna göre yeniden oluşturur (güçlendiriciye dönüşüm).</summary>
        Tile ReplaceTile(Vector2Int p)
        {
            var old = tiles[p.x, p.y];
            if (old != null) Destroy(old.gameObject);
            var tile = SpawnTile(p, GridToLocal(p));
            StartCoroutine(tile.Appear(appearDuration));
            return tile;
        }

        public Vector3 GridToLocal(Vector2Int p) => new Vector3(
            (p.x - (Board.Width - 1) * 0.5f) * cellSize,
            (p.y - (Board.Height - 1) * 0.5f) * cellSize,
            0f);

        public Vector3 GridToWorld(Vector2Int p) => transform.TransformPoint(GridToLocal(p));

        /// <summary>Hücredeki görsel taş (boşsa null).</summary>
        public Tile GetTile(Vector2Int p) => Board != null && Board.IsInside(p) ? tiles[p.x, p.y] : null;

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
                    TrySwap(a, b);
                }
            }
        }

        /// <summary>a'daki taşı b'ye kaydırmayı dener. Meşgulse ya da tahta dışındaysa false.</summary>
        public bool TrySwap(Vector2Int a, Vector2Int b)
        {
            if (!InputEnabled || IsBusy || Board == null) return false;
            if (!Board.IsInside(a) || !Board.IsInside(b) || (a - b).sqrMagnitude != 1) return false;
            if (SwapFilter != null && !SwapFilter(a, b)) return false;
            StartCoroutine(SwapRoutine(a, b));
            return true;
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

        /// <summary>Oyuncu a'daki taşı b'ye kaydırdı; kayan taş artık b'de.</summary>
        IEnumerator SwapRoutine(Vector2Int a, Vector2Int b)
        {
            IsBusy = true;

            bool valid = Board.IsValidSwap(a, b);
            cascadeStep = 0;
            SwapStarted?.Invoke();
            SwapCells(a, b);
            yield return AnimateSwap(a, b);

            if (!valid)
            {
                // Geçersiz hamle: geri al
                SwapRejected?.Invoke();
                SwapCells(a, b);
                yield return AnimateSwap(a, b);
                IsBusy = false;
                yield break;
            }

            MoveUsed?.Invoke();
            moldCleanedThisMove = false;

            var sa = Board.GetSpecial(a);
            var sb = Board.GetSpecial(b);
            bool hatInvolved = sa == SpecialKind.Hat || sb == SpecialKind.Hat;
            bool combo = sa != SpecialKind.None && sb != SpecialKind.None;
            if (hatInvolved || combo)
            {
                ComboTriggered?.Invoke(b);
                yield return ActivateSwapSpecials(moved: b, other: a);
            }

            yield return ResolveCascade(moved: b, other: a, afterPlayerMove: true);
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

        /// <summary>
        /// Takasla doğrudan tetiklenen güçlendiriciler: Şapka + malzeme, Şapka + güçlendirici,
        /// Şapka + Şapka ve iki güçlendirici kombosu.
        /// </summary>
        IEnumerator ActivateSwapSpecials(Vector2Int moved, Vector2Int other)
        {
            var sMoved = Board.GetSpecial(moved);
            var sOther = Board.GetSpecial(other);
            var cells = new HashSet<Vector2Int> { moved, other };
            var activated = new HashSet<Vector2Int> { moved, other };

            if (sMoved == SpecialKind.Hat && sOther == SpecialKind.Hat)
            {
                // Şapka + Şapka: tüm tahta
                cells.UnionWith(Board.AllCells());
                SpecialActivated?.Invoke(moved, SpecialKind.Hat);
                SpecialActivated?.Invoke(other, SpecialKind.Hat);
            }
            else if (sMoved == SpecialKind.Hat || sOther == SpecialKind.Hat)
            {
                var hat = sMoved == SpecialKind.Hat ? moved : other;
                var partner = hat == moved ? other : moved;
                var partnerKind = Board.GetSpecial(partner);
                SpecialActivated?.Invoke(hat, SpecialKind.Hat);

                if (partnerKind == SpecialKind.None)
                {
                    // Şapka + malzeme: o malzemenin tamamı
                    SpecialResolver.AddAllOfType(Board, cells, Board[partner]);
                }
                else
                {
                    // Şapka + Bıçak/Tencere: en yaygın malzemenin hepsi o güçlendiriciye dönüşüp patlar
                    int type = SpecialResolver.MostCommonType(Board);
                    var converted = new List<Vector2Int>();
                    foreach (var c in Board.AllCells())
                    {
                        if (Board[c] != type || Board.GetSpecial(c) != SpecialKind.None || !FilmRules.IsFree(Board, c)) continue;
                        var kind = partnerKind.IsKnife()
                            ? (rng.Next(2) == 0 ? SpecialKind.KnifeHorizontal : SpecialKind.KnifeVertical)
                            : partnerKind;
                        Board.SetSpecial(c, kind);
                        ReplaceTile(c);
                        converted.Add(c);
                    }
                    yield return new WaitForSeconds(appearDuration + 0.15f);
                    cells.UnionWith(converted);
                    activated.Remove(partner); // partner de kendi etkisini gösterir
                }
            }
            else
            {
                // İki güçlendirici kombosu
                cells.UnionWith(SpecialResolver.ComboArea(Board, sMoved, sOther, moved));
                SpecialActivated?.Invoke(moved, sMoved);
                SpecialActivated?.Invoke(other, sOther);
            }

            yield return ClearRoutine(cells, new List<SpecialSpawn>(), activated, blastCenter: moved);
        }

        IEnumerator ResolveCascade(Vector2Int? moved, Vector2Int? other, bool afterPlayerMove = false)
        {
            var matches = MatchFinder.FindAll(Board);
            while (matches.Count > 0)
            {
                var spawns = SpecialResolver.DetectSpawns(matches, moved, other);
                var cells = MatchFinder.CollectCells(matches);
                yield return ClearRoutine(cells, spawns, new HashSet<Vector2Int>(), blastCenter: null);

                moved = other = null; // zincirleme eşleşmelerde güçlendirici grubun ortasında doğar
                matches = MatchFinder.FindAll(Board);
            }

            // Bu hamlede hiç küf temizlenmediyse küf yavaşça yayılır
            if (afterPlayerMove && Level.HasMold)
            {
                var spread = MoldRules.AfterMove(Board, moldCleanedThisMove, ref movesWithoutMoldCleaning,
                    Level.moldSpreadEvery, Level.moldMax, rng);
                if (spread.HasValue)
                {
                    tiles[spread.Value.x, spread.Value.y]?.SetMold(true, animate: true);
                    MoldSpread?.Invoke(spread.Value);
                    yield return new WaitForSeconds(moldSpreadPause);
                }
            }

            // Her hamlede tencerelerin sayacı azalır; 0'a inen taşar (hamle cezası, sayaç başa döner)
            if (afterPlayerMove && Board.PotCount > 0)
            {
                var overflowed = PotRules.Tick(Board, Level.potTimer);
                foreach (var p in Board.AllCells())
                    if (Board.IsPot(p)) tiles[p.x, p.y]?.SetPotTimer(Board.PotTimer(p));
                foreach (var p in overflowed)
                {
                    tiles[p.x, p.y]?.PlayPotOverflow(PotRules.OverflowPenalty);
                    PotOverflowed?.Invoke(p);
                }
                if (overflowed.Count > 0) yield return new WaitForSeconds(potOverflowPause);
            }

            if (!Board.HasPossibleMove())
                yield return Reshuffle();

            BoardSettled?.Invoke();
        }

        /// <summary>
        /// Hücreleri (içlerindeki güçlendiricileri zincirleme tetikleyerek) patlatır, yeni güçlendiricileri
        /// yerleştirir, sonra düşürür ve doldurur.
        /// </summary>
        IEnumerator ClearRoutine(HashSet<Vector2Int> cells, List<SpecialSpawn> spawns,
            HashSet<Vector2Int> activated, Vector2Int? blastCenter)
        {
            var protectedCells = new HashSet<Vector2Int>();
            foreach (var s in spawns)
            {
                protectedCells.Add(s.Position);
                // Güçlendiricinin doğacağı hücrede zaten bir güçlendirici varsa önce o patlar
                if (Board.GetSpecial(s.Position) != SpecialKind.None && activated.Add(s.Position))
                {
                    SpecialActivated?.Invoke(s.Position, Board.GetSpecial(s.Position));
                    cells.UnionWith(SpecialResolver.EffectArea(Board, s.Position));
                }
            }

            foreach (var p in SpecialResolver.Expand(Board, cells, protectedCells, activated))
            {
                SpecialActivated?.Invoke(p, Board.GetSpecial(p));
                if (!blastCenter.HasValue) blastCenter = p;
            }

            // Filmli taşlar patlamaz; filmleri yırtılır, taş yerinde kalır (güçlendiricinin doğacağı hücre de)
            foreach (var s in spawns)
                if (FilmRules.TearAt(Board, s.Position)) OnFilmTorn(s.Position);
            foreach (var c in FilmRules.ExtractAndTear(Board, cells))
                OnFilmTorn(c);

            // Buz blokları patlamaz; onlar ve patlayan taşların komşusu olan buzlar bir kat çatlar
            var icePops = new List<IEnumerator>();
            foreach (var (c, left) in IceRules.ExtractAndCrack(Board, cells))
            {
                var ice = tiles[c.x, c.y];
                if (left > 0) ice?.SetIceLayers(left, animate: true);
                else if (ice != null)
                {
                    icePops.Add(ice.Pop(popDuration));
                    tiles[c.x, c.y] = null; // hücre boşaldı (IceRules), üstündekiler düşer
                }
                IceCracked?.Invoke(c, left);
            }

            // Tencereler patlamaz; onlar ve patlayan taşların komşusu olan tencereler ocaktan alınır
            foreach (var c in PotRules.ExtractAndRemove(Board, cells))
            {
                var pot = tiles[c.x, c.y];
                if (pot != null)
                {
                    icePops.Add(pot.Pop(popDuration));
                    tiles[c.x, c.y] = null; // hücre boşaldı, üstündekiler düşer
                }
                PotRemoved?.Invoke(c);
            }

            // Küflü taşlar patlamaz; onlar ve patlayan taşların komşusu olan küflüler temizlenir
            foreach (var c in MoldRules.ExtractAndClean(Board, cells))
            {
                moldCleanedThisMove = true;
                tiles[c.x, c.y]?.SetMold(false, animate: true);
                MoldCleaned?.Invoke(c);
            }

            // Patlayan taşların altındaki lekeler temizlenir (küflü taş patlamadığı için altındaki leke kalır)
            CleanDirt(cells);

            CellsCleared?.Invoke(cascadeStep++);

            // 1) Patlat (güçlendirici varsa merkezden dışa doğru dalga halinde)
            var counts = new Dictionary<IngredientData, int>();
            var pops = icePops;
            foreach (var c in cells)
            {
                var tile = tiles[c.x, c.y];
                if (tile == null) continue;
                if (tile.Ingredient != null)
                {
                    counts.TryGetValue(tile.Ingredient, out int n);
                    counts[tile.Ingredient] = n + 1;
                }
                float delay = blastCenter.HasValue ? Vector2Int.Distance(c, blastCenter.Value) * blastDelayPerCell : 0f;
                TileCollected?.Invoke(tile.Ingredient, tile.transform.position, delay);
                pops.Add(tile.Pop(popDuration, delay));
                tiles[c.x, c.y] = null;
                Board.ClearCell(c);
            }

            // 2) Yeni güçlendiricileri yerleştir
            foreach (var s in spawns)
            {
                Board[s.Position] = s.Type;
                Board.SetSpecial(s.Position, s.Kind);
                ReplaceTile(s.Position);
                SpecialCreated?.Invoke(s.Position, s.Kind);
            }

            yield return WaitAll(pops);

            foreach (var kv in counts)
                IngredientsCollected?.Invoke(kv.Key, kv.Value);

            yield return CollapseAndRefill();
        }

        IEnumerator CollapseAndRefill()
        {
            // Düşür
            var falls = new List<IEnumerator>();
            foreach (var (from, to) in Board.Collapse())
            {
                var tile = tiles[from.x, from.y];
                tiles[to.x, to.y] = tile;
                tiles[from.x, from.y] = null;
                tile.GridPos = to;
                falls.Add(tile.FallTo(GridToLocal(to), fallSpeed));
            }

            // Yeniden doldur: yeni taşlar tahtanın üstünden düşer
            var emptiesPerColumn = new int[Board.Width];
            foreach (var c in Board.AllCells())
                if (Board[c] == Board.Empty) emptiesPerColumn[c.x]++;

            // Tahtanın üst kenarı: yeni taşlar bu çizgiyi geçene kadar görünmez
            float topEdge = GridToLocal(new Vector2Int(0, Board.Height - 1)).y + cellSize * 0.5f;
            foreach (var p in Board.Refill(TypeCount, rng))
            {
                var spawnAt = GridToLocal(new Vector2Int(p.x, p.y + emptiesPerColumn[p.x]));
                var tile = SpawnTile(p, spawnAt);
                falls.Add(tile.FallTo(GridToLocal(p), fallSpeed, topEdge));
            }
            yield return WaitAll(falls);
        }

        IEnumerator Reshuffle()
        {
            var pops = new List<IEnumerator>();
            foreach (var tile in tiles)
                if (tile != null) pops.Add(tile.Pop(popDuration));
            yield return WaitAll(pops);

            BuildBoard(fresh: false); // küf yerinde kalır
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
