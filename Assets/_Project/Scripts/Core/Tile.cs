using System.Collections;
using DunyaMutfagi.Data;
using UnityEngine;

namespace DunyaMutfagi.Core
{
    /// <summary>
    /// Tahtadaki tek bir malzeme taşının görseli. Kök obje hareket eder,
    /// "Visual" çocuğu squash & stretch için ölçeklenir.
    /// </summary>
    public class Tile : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");

        public int Type { get; private set; }
        public IngredientData Ingredient { get; private set; }
        public Vector2Int GridPos { get; set; }

        Transform visual;

        public void Init(IngredientData ingredient, int type, Vector2Int gridPos, Material shadowMaterial = null)
        {
            Ingredient = ingredient;
            Type = type;
            GridPos = gridPos;
            name = $"Tile_{ingredient.id}";

            if (ingredient.modelPrefab != null)
            {
                visual = Instantiate(ingredient.modelPrefab, transform).transform;
            }
            else
            {
                // 3D model gelene kadar renkli yer tutucu
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(cube.GetComponent<Collider>());
                cube.transform.SetParent(transform, false);
                cube.transform.localScale = new Vector3(0.8f, 0.8f, 0.4f);
                var block = new MaterialPropertyBlock();
                block.SetColor(BaseColorId, ingredient.placeholderColor);
                block.SetColor(ColorId, ingredient.placeholderColor);
                cube.GetComponent<Renderer>().SetPropertyBlock(block);
                visual = new GameObject("Visual").transform;
                visual.SetParent(transform, false);
                cube.transform.SetParent(visual, false);
            }
            visual.name = "Visual";

            if (shadowMaterial != null)
                BlobShadow.Create(visual, shadowMaterial, SurfaceZ, new Vector2(0.06f, -0.12f), 1.05f);
        }

        /// <summary>Taşın arka yüzü = tahta yüzeyi (yer tutucu küp derinliği 0.4).</summary>
        public const float SurfaceZ = 0.2f;

        /// <summary>Yumuşak (ease-out) hareket; takas için.</summary>
        public IEnumerator MoveTo(Vector3 localTarget, float duration)
        {
            Vector3 start = transform.localPosition;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                float k = 1f - (1f - t / duration) * (1f - t / duration);
                transform.localPosition = Vector3.LerpUnclamped(start, localTarget, k);
                yield return null;
            }
            transform.localPosition = localTarget;
        }

        /// <summary>Hızlanarak düşme + yere değince küçük squash.</summary>
        public IEnumerator FallTo(Vector3 localTarget, float speed)
        {
            Vector3 start = transform.localPosition;
            float duration = Mathf.Max(0.05f, Vector3.Distance(start, localTarget) / speed);
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                transform.localPosition = Vector3.LerpUnclamped(start, localTarget, k * k);
                yield return null;
            }
            transform.localPosition = localTarget;
            yield return Squash(new Vector3(1.12f, 0.82f, 1.12f), 0.1f);
        }

        /// <summary>Eşleşmede büyüyüp kaybolma (GDD: squash & stretch ile patlama), sonra yok olur.</summary>
        public IEnumerator Pop(float duration)
        {
            float grow = duration * 0.4f;
            for (float t = 0; t < grow; t += Time.deltaTime)
            {
                visual.localScale = Vector3.one * Mathf.Lerp(1f, 1.25f, t / grow);
                yield return null;
            }
            float shrink = duration - grow;
            for (float t = 0; t < shrink; t += Time.deltaTime)
            {
                visual.localScale = Vector3.one * Mathf.Lerp(1.25f, 0f, t / shrink);
                yield return null;
            }
            Destroy(gameObject);
        }

        /// <summary>Yeni oluşan taşın küçükten büyüyerek belirmesi.</summary>
        public IEnumerator Appear(float duration)
        {
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                visual.localScale = Vector3.one * (1f + 0.15f * Mathf.Sin(k * Mathf.PI)) * k;
                yield return null;
            }
            visual.localScale = Vector3.one;
        }

        IEnumerator Squash(Vector3 squashScale, float duration)
        {
            float half = duration * 0.5f;
            for (float t = 0; t < half; t += Time.deltaTime)
            {
                visual.localScale = Vector3.Lerp(Vector3.one, squashScale, t / half);
                yield return null;
            }
            for (float t = 0; t < half; t += Time.deltaTime)
            {
                visual.localScale = Vector3.Lerp(squashScale, Vector3.one, t / half);
                yield return null;
            }
            visual.localScale = Vector3.one;
        }
    }
}
