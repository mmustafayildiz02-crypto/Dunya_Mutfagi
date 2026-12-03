using System.Collections;
using System.Collections.Generic;
using DunyaMutfagi.Core;
using DunyaMutfagi.Data;
using DunyaMutfagi.Gameplay;
using UnityEngine;

namespace DunyaMutfagi.Effects
{
    /// <summary>
    /// Oyun olaylarını efekt prefab'larına bağlar ve onları havuzda tutar (mobilde Instantiate/Destroy
    /// maliyetinden kaçınmak için). Prefab'lar VfxLibrary'den gelir.
    /// </summary>
    public class VfxSpawner : MonoBehaviour
    {
        [SerializeField] LevelSession session;
        [Tooltip("Kazanma efektinin çıkacağı nokta (ör. tabak).")]
        [SerializeField] Transform winAnchor;
        [Tooltip("Efektler taşların içinde kalmasın diye kameraya doğru bu kadar öne alınır.")]
        [SerializeField] float towardsCamera = 0.5f;

        VfxLibrary library;
        readonly Dictionary<Vfx, Queue<GameObject>> pools = new Dictionary<Vfx, Queue<GameObject>>();

        BoardController Board => session.Board;

        void Awake()
        {
            library = Resources.Load<VfxLibrary>("VfxLibrary");
            if (library == null) { Debug.LogWarning("Resources/VfxLibrary bulunamadı; efekt yok."); return; }
            foreach (var e in library.entries)
                for (int i = 0; i < e.prewarm; i++)
                    Release(e.id, Create(e));
        }

        void OnEnable()
        {
            Board.TileCollected += OnTileCollected;
            Board.SpecialActivated += OnSpecialActivated;
            Board.SpecialCreated += OnSpecialCreated;
            Board.ComboTriggered += OnCombo;
            Board.MoldCleaned += OnMoldCleaned;
            Board.MoldSpread += OnMoldSpread;
            session.StateChanged += OnStateChanged;
        }

        void OnDisable()
        {
            Board.TileCollected -= OnTileCollected;
            Board.SpecialActivated -= OnSpecialActivated;
            Board.SpecialCreated -= OnSpecialCreated;
            Board.ComboTriggered -= OnCombo;
            Board.MoldCleaned -= OnMoldCleaned;
            Board.MoldSpread -= OnMoldSpread;
            session.StateChanged -= OnStateChanged;
        }

        // ---------- Olaylar ----------

        void OnTileCollected(IngredientData ingredient, Vector3 worldPos, float delay)
        {
            Color tint = ingredient != null ? ingredient.placeholderColor : Color.white;
            Spawn(Vfx.TilePop, Forward(worldPos), Board.transform.rotation, tint, delay);
        }

        void OnSpecialActivated(Vector2Int cell, SpecialKind kind)
        {
            Vector3 pos = Forward(Board.GridToWorld(cell));
            Quaternion rot = Board.transform.rotation;
            switch (kind)
            {
                case SpecialKind.KnifeHorizontal: Spawn(Vfx.KnifeSlash, pos, rot); break;
                case SpecialKind.KnifeVertical: Spawn(Vfx.KnifeSlash, pos, rot * Quaternion.Euler(0f, 0f, 90f)); break;
                case SpecialKind.Pot: Spawn(Vfx.PotBurst, pos, rot); break;
                case SpecialKind.Hat: Spawn(Vfx.HatVortex, pos, rot); break;
            }
        }

        void OnSpecialCreated(Vector2Int cell, SpecialKind _) =>
            Spawn(Vfx.SpecialCreated, Forward(Board.GridToWorld(cell)), Board.transform.rotation);

        void OnCombo(Vector2Int cell) =>
            Spawn(Vfx.Combo, Forward(Board.GridToWorld(cell)), Board.transform.rotation);

        void OnMoldCleaned(Vector2Int cell) =>
            Spawn(Vfx.MoldClean, Forward(Board.GridToWorld(cell)), Board.transform.rotation);

        void OnMoldSpread(Vector2Int cell) =>
            Spawn(Vfx.MoldSpread, Forward(Board.GridToWorld(cell)), Board.transform.rotation);

        void OnStateChanged(LevelState state)
        {
            if (state == LevelState.Won && winAnchor != null)
                Spawn(Vfx.WinConfetti, winAnchor.position, Quaternion.identity);
        }

        Vector3 Forward(Vector3 worldPos) => worldPos - Board.transform.forward * towardsCamera;

        // ---------- Havuz ----------

        public void Spawn(Vfx id, Vector3 position, Quaternion rotation, Color? tint = null, float delay = 0f)
        {
            var entry = library != null ? library.Get(id) : null;
            if (entry == null || entry.prefab == null) return;
            if (delay > 0f) StartCoroutine(SpawnLater(entry, position, rotation, tint, delay));
            else Play(entry, position, rotation, tint);
        }

        IEnumerator SpawnLater(VfxLibrary.Entry entry, Vector3 position, Quaternion rotation, Color? tint, float delay)
        {
            yield return new WaitForSeconds(delay);
            Play(entry, position, rotation, tint);
        }

        void Play(VfxLibrary.Entry entry, Vector3 position, Quaternion rotation, Color? tint)
        {
            var go = Take(entry);
            go.transform.SetPositionAndRotation(position, rotation);
            go.SetActive(true);
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (entry.tintWithIngredient && tint.HasValue)
                {
                    var main = ps.main;
                    main.startColor = tint.Value;
                }
                ps.Clear(true);
                ps.Play(true);
            }
            StartCoroutine(ReleaseLater(entry.id, go, entry.lifetime));
        }

        IEnumerator ReleaseLater(Vfx id, GameObject go, float lifetime)
        {
            yield return new WaitForSeconds(lifetime);
            if (go != null) Release(id, go);
        }

        GameObject Take(VfxLibrary.Entry entry)
        {
            if (pools.TryGetValue(entry.id, out var q) && q.Count > 0) return q.Dequeue();
            return Create(entry);
        }

        GameObject Create(VfxLibrary.Entry entry)
        {
            var go = Instantiate(entry.prefab, transform);
            go.name = $"VFX_{entry.id}";
            go.SetActive(false);
            return go;
        }

        void Release(Vfx id, GameObject go)
        {
            go.SetActive(false);
            if (!pools.TryGetValue(id, out var q)) pools[id] = q = new Queue<GameObject>();
            q.Enqueue(go);
        }
    }
}
