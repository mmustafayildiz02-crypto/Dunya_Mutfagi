using System.Collections;
using UnityEngine;

namespace DunyaMutfagi.Core
{
    /// <summary>
    /// Kirli tezgâh lekesinin yer tutucu görseli: kodla üretilen düzensiz kahverengi leke dokusu.
    /// Tahta zemininde düz bir quad olarak çizilir (taş gölgesiyle aynı yöntem); hedef panelinde ikon olarak da kullanılır.
    /// Gerçek leke çizimi gelince yalnızca bu dosya değişir.
    /// </summary>
    public class DirtStain : MonoBehaviour
    {
        public static readonly Color Tint = new Color(0.30f, 0.17f, 0.07f, 0.85f);
        const int TexSize = 64;

        static Texture2D texture;
        static Sprite sprite;

        /// <summary>Leke dokusu (alfa kanalında düzensiz yumuşak kenarlı leke).</summary>
        public static Texture2D Texture
        {
            get
            {
                if (texture != null) return texture;
                texture = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, false)
                {
                    name = "Tex_DirtStain",
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.DontSave,
                };
                // Hücreyi dolduran yuvarlatılmış kare (kenarı dalgalı) + üstünde koyu benekler.
                // Taş hücrenin ortasını örttüğü için leke taşların arasındaki boşlukta görünür.
                var spots = new[]
                {
                    new Vector3(0.18f, 0.22f, 0.10f), new Vector3(0.80f, 0.30f, 0.12f), new Vector3(0.70f, 0.84f, 0.09f),
                    new Vector3(0.24f, 0.78f, 0.11f), new Vector3(0.50f, 0.12f, 0.07f), new Vector3(0.88f, 0.60f, 0.07f),
                };
                var pixels = new Color32[TexSize * TexSize];
                for (int y = 0; y < TexSize; y++)
                    for (int x = 0; x < TexSize; x++)
                    {
                        var uv = new Vector2((x + 0.5f) / TexSize, (y + 0.5f) / TexSize);
                        var c = uv - new Vector2(0.5f, 0.5f);
                        float angle = Mathf.Atan2(c.y, c.x);
                        float wobble = 0.025f * Mathf.Sin(angle * 5f) + 0.015f * Mathf.Sin(angle * 11f + 1.3f);
                        // Yuvarlatılmış kare mesafesi (0,5 kenar, 0,12 köşe yarıçapı)
                        var q = new Vector2(Mathf.Abs(c.x), Mathf.Abs(c.y)) - new Vector2(0.36f, 0.36f);
                        float box = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude - 0.10f;
                        float a = Mathf.Clamp01((-box + wobble) * 30f);

                        float shade = 1f;
                        foreach (var s in spots)
                        {
                            float d = Vector2.Distance(uv, new Vector2(s.x, s.y)) / s.z;
                            shade = Mathf.Min(shade, Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(d)));
                        }
                        byte g = (byte)(255 * shade);
                        pixels[y * TexSize + x] = new Color32(g, g, g, (byte)(255 * a));
                    }
                texture.SetPixels32(pixels);
                texture.Apply();
                return texture;
            }
        }

        /// <summary>Hedef paneli ikonu (rengi <see cref="Tint"/> ile verilir).</summary>
        public static Sprite IconSprite
        {
            get
            {
                if (sprite == null)
                {
                    sprite = Sprite.Create(Texture, new Rect(0, 0, TexSize, TexSize), new Vector2(0.5f, 0.5f));
                    sprite.name = "Sprite_DirtStain";
                    sprite.hideFlags = HideFlags.DontSave;
                }
                return sprite;
            }
        }

        /// <summary>Taş gölgesi materyalinden türetilmiş leke materyali (şeffaf, ışıksız).</summary>
        public static Material CreateMaterial(Material template)
        {
            var mat = template != null
                ? new Material(template)
                : new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            mat.name = "Mat_DirtStain";
            mat.mainTexture = Texture;
            mat.color = Tint;
            return mat;
        }

        /// <summary>Hücrenin zemininde leke quad'ı oluşturur (taş gölgesinin arkasında kalır).</summary>
        public static DirtStain Create(Transform parent, Material material, Vector3 cellLocalPos, float surfaceZ, float size, int seed)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "DirtStain";
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(parent, false);
            // Her lekeyi 90°'nin katlarıyla döndür: kare kalır ama benekler hepsinde aynı yerde olmaz
            var rng = new System.Random(seed);
            float angle = rng.Next(4) * 90f;
            float scale = size;
            quad.transform.localPosition = new Vector3(cellLocalPos.x, cellLocalPos.y, surfaceZ - 0.002f);
            quad.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            quad.transform.localScale = new Vector3(scale, scale, 1f);

            var r = quad.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return quad.AddComponent<DirtStain>();
        }

        /// <summary>Leke silinir: küçülerek kaybolur, sonra yok edilir.</summary>
        public void Wipe(float duration)
        {
            if (!Application.isPlaying || !isActiveAndEnabled) { Destroy(gameObject); return; }
            StartCoroutine(WipeRoutine(duration));
        }

        IEnumerator WipeRoutine(float duration)
        {
            var start = transform.localScale;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                transform.localScale = start * (1f - k * k);
                transform.localRotation *= Quaternion.Euler(0f, 0f, 360f * Time.deltaTime);
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
