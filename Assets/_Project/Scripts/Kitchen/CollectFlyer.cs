using System.Collections;
using System.Collections.Generic;
using DunyaMutfagi.Data;
using DunyaMutfagi.Gameplay;
using UnityEngine;

namespace DunyaMutfagi.Kitchen
{
    /// <summary>
    /// Patlayan hedef malzemelerin küçük bir kopyasını kavis çizerek tabağa uçurur (GDD 4).
    /// Tabak, parça vardığında dolar; böylece ilerleme görsel olarak eşzamanlı hissedilir.
    /// </summary>
    public class CollectFlyer : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] LevelSession session;
        [SerializeField] PlateView plate;
        [SerializeField] float duration = 0.55f;
        [SerializeField] float arcHeight = 2.5f;
        [SerializeField] float startScale = 0.6f;
        [SerializeField] float endScale = 0.25f;

        readonly Dictionary<IngredientData, int> inFlight = new Dictionary<IngredientData, int>();
        readonly List<GameObject> flyers = new List<GameObject>();

        void OnEnable()
        {
            session.Board.TileCollected += OnTileCollected;
            session.StateChanged += OnStateChanged;
        }

        void OnDisable()
        {
            session.Board.TileCollected -= OnTileCollected;
            session.StateChanged -= OnStateChanged;
        }

        void OnStateChanged(LevelState state)
        {
            if (state != LevelState.Playing) return;
            // Tekrar: yoldaki parçaları temizle
            StopAllCoroutines();
            foreach (var f in flyers) if (f != null) Destroy(f);
            flyers.Clear();
            inFlight.Clear();
        }

        void OnTileCollected(IngredientData ingredient, Vector3 worldPos, float delay)
        {
            if (ingredient == null || session.State != LevelState.Playing) return;
            inFlight.TryGetValue(ingredient, out int n);
            if (!plate.WantsMore(ingredient, n)) return;
            inFlight[ingredient] = n + 1;
            StartCoroutine(Fly(ingredient, worldPos, delay));
        }

        IEnumerator Fly(IngredientData ingredient, Vector3 from, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);

            var go = CreateVisual(ingredient);
            flyers.Add(go);
            var t = go.transform;
            t.position = from;

            Vector3 to = plate.FlyTarget.position;
            Vector3 control = Vector3.Lerp(from, to, 0.5f) + Vector3.up * arcHeight + Vector3.back * 1.5f;
            Quaternion spin = Quaternion.Euler(Random.Range(-1f, 1f) * 360f, Random.Range(-1f, 1f) * 360f, 0f);

            for (float time = 0; time < duration; time += Time.deltaTime)
            {
                float k = time / duration;
                float e = k * k * (3f - 2f * k);
                // İkinci dereceden Bezier kavisi
                t.position = (1 - e) * (1 - e) * from + 2 * (1 - e) * e * control + e * e * plate.FlyTarget.position;
                t.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, e);
                t.rotation = Quaternion.Slerp(Quaternion.identity, spin, e);
                yield return null;
            }

            flyers.Remove(go);
            Destroy(go);
            inFlight[ingredient] = Mathf.Max(0, inFlight[ingredient] - 1);
            plate.OnIngredientArrived(ingredient);
        }

        GameObject CreateVisual(IngredientData ingredient)
        {
            GameObject go;
            if (ingredient.modelPrefab != null)
            {
                go = Instantiate(ingredient.modelPrefab);
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(go.GetComponent<Collider>());
                var block = new MaterialPropertyBlock();
                block.SetColor(BaseColorId, ingredient.placeholderColor);
                go.GetComponent<Renderer>().SetPropertyBlock(block);
            }
            go.name = $"Flyer_{ingredient.id}";
            go.transform.SetParent(transform, true);
            return go;
        }
    }
}
