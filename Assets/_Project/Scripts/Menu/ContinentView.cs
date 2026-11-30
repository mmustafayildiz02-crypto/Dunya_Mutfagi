using DunyaMutfagi.Data;
using UnityEngine;

namespace DunyaMutfagi.Menu
{
    /// <summary>
    /// Küre üzerindeki bir kıta: seçim için merkez yönü ve kapsama açısı,
    /// ekrana gelince yumuşak emissive parlama (GDD 3: kenar/emissive vurgusu).
    /// </summary>
    public class ContinentView : MonoBehaviour
    {
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        [Tooltip("WorldData.continents içindeki sıra.")]
        [SerializeField] int continentIndex;
        [Tooltip("Dokunma ile seçim için kıtanın merkezden kapsadığı açı (derece).")]
        [SerializeField] float pickRadiusDegrees = 30f;
        [SerializeField] Color glowColor = new Color(1f, 0.85f, 0.35f);
        [SerializeField] float glowIntensity = 0.3f;
        [SerializeField] float glowSpeed = 5f;

        Renderer[] renderers;
        MaterialPropertyBlock block;
        float glow;
        float glowTarget;

        public int ContinentIndex => continentIndex;
        public float PickRadiusDegrees => pickRadiusDegrees;
        public Vector3 LocalDirection { get; private set; }

        public void Init(WorldData world)
        {
            LocalDirection = WorldData.LatLonToDirection(world.continents[continentIndex].latLon);
            renderers = GetComponentsInChildren<Renderer>();
            block = new MaterialPropertyBlock();
            Apply();
        }

        public void SetHighlighted(bool on) => glowTarget = on ? 1f : 0f;

        void Update()
        {
            if (Mathf.Approximately(glow, glowTarget)) return;
            glow = Mathf.MoveTowards(glow, glowTarget, glowSpeed * Time.deltaTime);
            Apply();
        }

        void Apply()
        {
            if (renderers == null) return;
            Color c = glowColor * (glow * glowIntensity);
            foreach (var r in renderers)
            {
                r.GetPropertyBlock(block);
                block.SetColor(EmissionId, c);
                r.SetPropertyBlock(block);
            }
        }
    }
}
