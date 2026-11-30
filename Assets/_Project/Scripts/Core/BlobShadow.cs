using UnityEngine;

namespace DunyaMutfagi.Core
{
    /// <summary>
    /// Taşın arkasındaki tahta yüzeyine düşen yumuşak yuvarlak gölge (GDD 2: drop/blob shadow).
    /// Taşın Visual'ı altında yaşar; böylece patlama/squash animasyonlarıyla birlikte ölçeklenir.
    /// </summary>
    public class BlobShadow : MonoBehaviour
    {
        /// <summary>Verilen ebeveynin altına gölge quad'ı oluşturur.</summary>
        public static BlobShadow Create(Transform parent, Material material, float surfaceZ, Vector2 offset, float size)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "BlobShadow";
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(parent, false);
            // Tahta yüzeyinin hemen önünde, ışığa göre hafif aşağı kaydırılmış
            quad.transform.localPosition = new Vector3(offset.x, offset.y, surfaceZ - 0.005f);
            quad.transform.localScale = new Vector3(size, size, 1f);

            var r = quad.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;

            return quad.AddComponent<BlobShadow>();
        }
    }
}
