using System.Collections;
using System.Collections.Generic;
using DunyaMutfagi.Data;
using DunyaMutfagi.Gameplay;
using UnityEngine;

namespace DunyaMutfagi.Kitchen
{
    /// <summary>
    /// Şefin tuttuğu tabak: DishData katmanlarını oluşturur ve tabağa varan malzemelere göre
    /// katman katman doldurur (GDD 4: saydamlık yerine 3D katmanlar). Kazanınca son katman ve buhar.
    /// </summary>
    public class PlateView : MonoBehaviour
    {
        [SerializeField] LevelSession session;
        [Tooltip("Katmanların oluşturulacağı, tabağın üst yüzeyindeki nokta.")]
        [SerializeField] Transform layerRoot;
        [Tooltip("Uçan parçaların hedeflediği nokta.")]
        [SerializeField] Transform flyTarget;
        [SerializeField] ParticleSystem steam;
        [SerializeField] float growSpeed = 4f;
        [SerializeField] float winLayerDelay = 0.4f;

        class LayerInstance
        {
            public DishData.Layer Def;
            public GameObject Root;
            public Transform[] Pieces;
            public int PiecesShown;
            public float TargetScale;
            public float CurrentScale;
        }

        readonly List<LayerInstance> layers = new List<LayerInstance>();
        readonly Dictionary<IngredientData, int> arrived = new Dictionary<IngredientData, int>();

        public Transform FlyTarget => flyTarget;

        void OnEnable()
        {
            session.StateChanged += OnStateChanged;
            session.Restarted += Build;
        }

        void OnDisable()
        {
            session.StateChanged -= OnStateChanged;
            session.Restarted -= Build;
        }

        void Start() => Build();

        void Build()
        {
            StopAllCoroutines();
            foreach (var l in layers) Destroy(l.Root);
            layers.Clear();
            arrived.Clear();
            if (steam != null) steam.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var dish = session.Level != null ? session.Level.dish : null;
            if (dish == null) return;

            foreach (var def in dish.layers)
            {
                if (def.prefab == null) continue;
                var root = Instantiate(def.prefab, layerRoot);
                var inst = new LayerInstance { Def = def, Root = root };
                if (def.mode == DishData.LayerMode.CountUp)
                {
                    inst.Pieces = new Transform[root.transform.childCount];
                    for (int i = 0; i < inst.Pieces.Length; i++)
                    {
                        inst.Pieces[i] = root.transform.GetChild(i);
                        inst.Pieces[i].gameObject.SetActive(false);
                    }
                }
                else
                {
                    root.transform.localScale = Vector3.zero;
                    root.SetActive(false);
                }
                layers.Add(inst);
            }
        }

        /// <summary>Bir malzeme parçası tabağa vardığında (ses/efekt için).</summary>
        public event System.Action<IngredientData> IngredientArrived;

        /// <summary>Uçan bir malzeme parçası tabağa vardı.</summary>
        public void OnIngredientArrived(IngredientData ingredient)
        {
            IngredientArrived?.Invoke(ingredient);
            arrived.TryGetValue(ingredient, out int n);
            arrived[ingredient] = n + 1;
            UpdateLayersFor(ingredient);
        }

        /// <summary>Bu malzemeden tabağın görsel olarak alabileceği daha parça var mı?</summary>
        public bool WantsMore(IngredientData ingredient, int inFlight)
        {
            arrived.TryGetValue(ingredient, out int n);
            return n + inFlight < TargetFor(ingredient);
        }

        int TargetFor(IngredientData ingredient)
        {
            foreach (var g in session.Goals)
                if (g.Ingredient == ingredient) return g.Target;
            return 0;
        }

        float ProgressFor(IngredientData ingredient)
        {
            int target = TargetFor(ingredient);
            if (target <= 0) return 0f;
            arrived.TryGetValue(ingredient, out int n);
            return Mathf.Clamp01((float)n / target);
        }

        void UpdateLayersFor(IngredientData ingredient)
        {
            foreach (var l in layers)
                if (l.Def.drivenBy == ingredient)
                    ApplyProgress(l, ProgressFor(ingredient));
        }

        void ApplyProgress(LayerInstance l, float progress)
        {
            switch (l.Def.mode)
            {
                case DishData.LayerMode.CountUp:
                    int shouldShow = Mathf.CeilToInt(progress * l.Pieces.Length);
                    while (l.PiecesShown < shouldShow)
                    {
                        var piece = l.Pieces[l.PiecesShown++];
                        piece.gameObject.SetActive(true);
                        StartCoroutine(PopIn(piece));
                    }
                    break;
                case DishData.LayerMode.Grow:
                    l.Root.SetActive(progress > 0f);
                    l.TargetScale = progress;
                    break;
            }
        }

        void Update()
        {
            foreach (var l in layers)
            {
                if (l.Def.mode == DishData.LayerMode.CountUp) continue;
                if (Mathf.Approximately(l.CurrentScale, l.TargetScale)) continue;
                l.CurrentScale = Mathf.MoveTowards(l.CurrentScale, l.TargetScale, growSpeed * Time.deltaTime);
                // Hafif aşma (overshoot) ile yumuşak büyüme
                float s = l.CurrentScale * (1f + 0.12f * Mathf.Sin(l.CurrentScale * Mathf.PI));
                l.Root.transform.localScale = Vector3.one * s;
            }
        }

        void OnStateChanged(LevelState state)
        {
            if (state == LevelState.Won) StartCoroutine(WinSequence());
        }

        IEnumerator WinSequence()
        {
            // Yolda kalan parçalar olabilir: hedefe bağlı katmanları tamamla
            foreach (var l in layers)
                if (l.Def.mode != DishData.LayerMode.OnWin)
                    ApplyProgress(l, 1f);

            yield return new WaitForSeconds(winLayerDelay);
            foreach (var l in layers)
            {
                if (l.Def.mode != DishData.LayerMode.OnWin) continue;
                l.Root.SetActive(true);
                l.TargetScale = 1f;
            }
            if (steam != null) steam.Play();
        }

        static IEnumerator PopIn(Transform piece)
        {
            Vector3 full = piece.localScale;
            const float duration = 0.18f;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                piece.localScale = full * (k + 0.25f * Mathf.Sin(k * Mathf.PI));
                yield return null;
            }
            piece.localScale = full;
        }
    }
}
