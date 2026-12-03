using System.Collections;
using DunyaMutfagi.Data;
using UnityEngine;

namespace DunyaMutfagi.Core
{
    /// <summary>
    /// Tahtadaki tek bir taşın görseli (malzeme ya da güçlendirici). Kök obje hareket eder,
    /// "Visual" çocuğu squash & stretch için ölçeklenir.
    /// </summary>
    public class Tile : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int MetallicId = Shader.PropertyToID("_Metallic");
        static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");

        static readonly Color Silver = new Color(0.85f, 0.88f, 0.92f);
        static readonly Color WoodHandle = new Color(0.45f, 0.26f, 0.12f);
        static readonly Color PotRed = new Color(0.82f, 0.12f, 0.10f);
        static readonly Color HatWhite = new Color(0.98f, 0.98f, 0.97f);
        static readonly Color Gold = new Color(0.95f, 0.72f, 0.20f);

        /// <summary>Taşın arka yüzü = tahta yüzeyi (yer tutucu küp derinliği 0.4).</summary>
        public const float SurfaceZ = 0.2f;

        public int Type { get; private set; }
        /// <summary>Şapka için null (rengi yok).</summary>
        public IngredientData Ingredient { get; private set; }
        public SpecialKind Special { get; private set; }
        public Vector2Int GridPos { get; set; }

        Transform visual;

        public void Init(IngredientData ingredient, int type, SpecialKind special, Vector2Int gridPos, Material shadowMaterial = null)
        {
            Ingredient = ingredient;
            Type = type;
            Special = special;
            GridPos = gridPos;
            name = special == SpecialKind.None ? $"Tile_{ingredient.id}" : $"Special_{special}_{ingredient?.id}";

            visual = new GameObject("Visual").transform;
            visual.SetParent(transform, false);

            Color ingColor = ingredient != null ? ingredient.placeholderColor : Color.white;
            var powerUps = PowerUpLibrary.Instance;
            switch (special)
            {
                case SpecialKind.None:
                    if (ingredient.modelPrefab != null)
                        Instantiate(ingredient.modelPrefab, visual);
                    else
                        AddPart(visual, PrimitiveType.Cube, ingColor, new Vector3(0.8f, 0.8f, 0.4f), Vector3.zero, Quaternion.identity);
                    break;

                case SpecialKind.KnifeHorizontal:
                case SpecialKind.KnifeVertical:
                    bool vertical = special == SpecialKind.KnifeVertical;
                    if (!TryBuildModel(powerUps != null ? powerUps.knife : null, ingColor, true, vertical ? 90f : 0f))
                        BuildKnife(ingColor, vertical);
                    break;

                case SpecialKind.Pot:
                    if (!TryBuildModel(powerUps != null ? powerUps.pot : null, ingColor, true, 0f))
                        BuildPot(ingColor);
                    break;

                case SpecialKind.Hat:
                    if (!TryBuildModel(powerUps != null ? powerUps.hat : null, ingColor, false, 0f))
                        BuildHat();
                    break;
            }

            if (shadowMaterial != null)
                BlobShadow.Create(visual, shadowMaterial, SurfaceZ, new Vector2(0.06f, -0.12f), 1.05f);
        }

        // ---------- Güçlendirici modelleri (Resources/PowerUpLibrary) ----------

        /// <summary>
        /// Yuvada prefab varsa modeli kurar: istenirse arkasına malzeme renginde taban koyar,
        /// "Tint" çocuğunu malzeme rengine boyar, Z ekseninde döndürür (dikey bıçak). Prefab yoksa false.
        /// </summary>
        bool TryBuildModel(PowerUpLibrary.Slot slot, Color ingColor, bool hasIngredient, float zRotation)
        {
            if (slot == null || slot.prefab == null) return false;

            if (hasIngredient && slot.ingredientBase)
            {
                // Tahtaya dayalı ince renkli plaka: model ne kadar kalın olursa olsun arkasında kalır
                AddPart(visual, PrimitiveType.Cube, ingColor, new Vector3(0.72f, 0.72f, 0.1f),
                    new Vector3(0f, 0f, SurfaceZ - 0.05f), Quaternion.identity).name = "IngredientBase";
            }

            var model = Instantiate(slot.prefab, visual);
            model.name = slot.prefab.name;
            model.transform.localRotation = Quaternion.Euler(0f, 0f, zRotation) * model.transform.localRotation;

            if (hasIngredient) ApplyTint(model.transform, ingColor);
            return true;
        }

        /// <summary>Modelde "Tint" adlı çocuklar varsa altlarındaki tüm renderer'ları verilen renge boyar.</summary>
        internal static int ApplyTint(Transform root, Color color)
        {
            int painted = 0;
            var block = new MaterialPropertyBlock();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name != PowerUpLibrary.TintChildName) continue;
                foreach (var r in t.GetComponentsInChildren<Renderer>(true))
                {
                    r.GetPropertyBlock(block);
                    block.SetColor(BaseColorId, color);
                    block.SetColor(ColorId, color);
                    r.SetPropertyBlock(block);
                    painted++;
                }
            }
            return painted;
        }

        // ---------- Yer tutucu güçlendirici görselleri (yuva boşken) ----------

        void BuildKnife(Color ingColor, bool vertical)
        {
            // Malzeme rengindeki taban: hangi malzemeyle eşleşeceği okunsun
            AddPart(visual, PrimitiveType.Cube, ingColor, new Vector3(0.62f, 0.62f, 0.36f), Vector3.zero, Quaternion.identity);
            var knife = new GameObject("Knife").transform;
            knife.SetParent(visual, false);
            knife.localRotation = Quaternion.Euler(0, 0, vertical ? 90f : 0f);
            AddPart(knife, PrimitiveType.Cube, Silver, new Vector3(0.62f, 0.17f, 0.08f), new Vector3(0.12f, 0f, -0.24f), Quaternion.identity, 1f, 0.9f);
            AddPart(knife, PrimitiveType.Cube, WoodHandle, new Vector3(0.28f, 0.14f, 0.12f), new Vector3(-0.32f, 0f, -0.24f), Quaternion.identity);
        }

        void BuildPot(Color ingColor)
        {
            var faceCamera = Quaternion.Euler(90f, 0f, 0f);
            AddPart(visual, PrimitiveType.Cylinder, ingColor, new Vector3(0.78f, 0.2f, 0.78f), Vector3.zero, faceCamera);
            AddPart(visual, PrimitiveType.Cylinder, PotRed, new Vector3(0.6f, 0.03f, 0.6f), new Vector3(0f, 0f, -0.22f), faceCamera, 0.3f, 0.7f);
            AddPart(visual, PrimitiveType.Sphere, PotRed, new Vector3(0.18f, 0.18f, 0.18f), new Vector3(0f, 0f, -0.27f), Quaternion.identity, 0.3f, 0.7f);
        }

        void BuildHat()
        {
            AddPart(visual, PrimitiveType.Sphere, HatWhite, new Vector3(0.78f, 0.7f, 0.5f), new Vector3(0f, 0.06f, 0f), Quaternion.identity);
            AddPart(visual, PrimitiveType.Cube, Gold, new Vector3(0.7f, 0.14f, 0.45f), new Vector3(0f, -0.26f, 0f), Quaternion.identity, 0.8f, 0.8f);
        }

        static GameObject AddPart(Transform parent, PrimitiveType shape, Color color, Vector3 scale, Vector3 localPos,
            Quaternion localRot, float metallic = 0f, float smoothness = 0.5f)
        {
            var go = GameObject.CreatePrimitive(shape);
            var collider = go.GetComponent<Collider>();
            if (Application.isPlaying) Destroy(collider);
            else DestroyImmediate(collider); // EditMode testleri
            var lib = PowerUpLibrary.Instance;
            if (lib != null && lib.placeholderMaterial != null)
                go.GetComponent<Renderer>().sharedMaterial = lib.placeholderMaterial;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = scale;
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, color);
            block.SetColor(ColorId, color);
            block.SetFloat(MetallicId, metallic);
            block.SetFloat(SmoothnessId, smoothness);
            go.GetComponent<Renderer>().SetPropertyBlock(block);
            return go;
        }

        // ---------- Küf ----------

        // Bozulmuş hissi: mat gri-yeşil örtü, üstünde koyu/açık tüy kümeleri ve beyaz spor noktaları
        static readonly Color MoldBase = new Color(0.55f, 0.61f, 0.48f);
        static readonly Color MoldDark = new Color(0.40f, 0.47f, 0.34f);
        static readonly Color MoldLight = new Color(0.70f, 0.75f, 0.62f);
        static readonly Color MoldSpore = new Color(0.93f, 0.95f, 0.89f);

        // Tüy kümeleri: (x, y, boyut); örtünün yüzeyine gömülü
        static readonly Vector3[] MoldTufts =
        {
            new Vector3(-0.2f, 0.18f, 0.24f), new Vector3(0.06f, 0.24f, 0.2f), new Vector3(0.24f, 0.1f, 0.22f),
            new Vector3(-0.24f, -0.06f, 0.2f), new Vector3(0.0f, 0.0f, 0.26f), new Vector3(0.22f, -0.18f, 0.2f),
            new Vector3(-0.1f, -0.24f, 0.22f), new Vector3(0.12f, -0.02f, 0.16f),
        };

        static readonly Vector2[] MoldSpores =
        {
            new Vector2(-0.12f, 0.08f), new Vector2(0.16f, 0.22f), new Vector2(0.28f, -0.04f),
            new Vector2(-0.26f, -0.2f), new Vector2(0.04f, -0.16f),
        };

        Transform moldRoot;

        public bool IsMoldy => moldRoot != null;

        /// <summary>Küf kaplamasını ekler/kaldırır. animate: yayılırken büyür, temizlenirken kabarıp söner.</summary>
        public void SetMold(bool on, bool animate)
        {
            if (on)
            {
                if (moldRoot != null) return;
                moldRoot = new GameObject("Mold").transform;
                moldRoot.SetParent(visual, false);
                // Örtü taşın büyük kısmını kapatır; kenarlarda taşın rengi seçilir
                AddPart(moldRoot, PrimitiveType.Sphere, MoldBase, new Vector3(0.84f, 0.84f, 0.3f),
                    new Vector3(0f, 0f, -0.2f), Quaternion.identity, 0f, 0.05f).name = "Coat";
                for (int i = 0; i < MoldTufts.Length; i++)
                {
                    var s = MoldTufts[i];
                    AddPart(moldRoot, PrimitiveType.Sphere, i % 3 == 0 ? MoldLight : MoldDark,
                        new Vector3(s.z, s.z, s.z * 0.55f), new Vector3(s.x, s.y, -0.3f), Quaternion.identity, 0f, 0.05f);
                }
                foreach (var p in MoldSpores)
                    AddPart(moldRoot, PrimitiveType.Sphere, MoldSpore, new Vector3(0.07f, 0.07f, 0.05f),
                        new Vector3(p.x, p.y, -0.37f), Quaternion.identity, 0f, 0.3f);
                if (animate && Application.isPlaying) StartCoroutine(GrowMold(moldRoot, 0.35f));
            }
            else
            {
                if (moldRoot == null) return;
                var root = moldRoot;
                moldRoot = null;
                if (animate && Application.isPlaying) StartCoroutine(PuffMold(root, 0.3f));
                else if (Application.isPlaying) Destroy(root.gameObject);
                else DestroyImmediate(root.gameObject);
            }
        }

        static IEnumerator GrowMold(Transform root, float duration)
        {
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                if (!root) yield break;
                float k = t / duration;
                root.localScale = Vector3.one * (k + 0.25f * Mathf.Sin(k * Mathf.PI));
                yield return null;
            }
            if (root) root.localScale = Vector3.one;
        }

        static IEnumerator PuffMold(Transform root, float duration)
        {
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                if (!root) yield break;
                float k = t / duration;
                root.localScale = Vector3.one * Mathf.Lerp(1f, 1.4f, k) * (1f - k * k);
                yield return null;
            }
            if (root) Destroy(root.gameObject);
        }

        // ---------- Streç film ----------

        // Sarılmış paket hissi: taşın önünden geçen parlak çapraz bantlar, kenar çerçevesi ve ışık çizgisi.
        // Not: placeholder malzeme opak olduğundan bantlar ince tutuldu; taşın rengi aralardan seçilir.
        static readonly Color FilmBand = new Color(0.86f, 0.93f, 0.98f);
        static readonly Color FilmEdge = new Color(0.74f, 0.84f, 0.92f);
        static readonly Color FilmShine = new Color(1f, 1f, 1f);

        Transform filmRoot;

        public bool IsFilmed => filmRoot != null;

        /// <summary>Streç film kaplamasını ekler/kaldırır. animate: kaldırılırken gerilip yırtılır.</summary>
        public void SetFilm(bool on, bool animate)
        {
            if (on)
            {
                if (filmRoot != null) return;
                filmRoot = new GameObject("Film").transform;
                filmRoot.SetParent(visual, false);
                const float z = -0.36f, s = 0.86f, t = 0.07f;
                // Çapraz bantlar
                AddPart(filmRoot, PrimitiveType.Cube, FilmBand, new Vector3(s * 1.2f, 0.13f, 0.03f),
                    new Vector3(0f, 0f, z), Quaternion.Euler(0f, 0f, 35f), 0f, 0.95f);
                AddPart(filmRoot, PrimitiveType.Cube, FilmBand, new Vector3(s * 1.2f, 0.13f, 0.03f),
                    new Vector3(0f, 0f, z - 0.01f), Quaternion.Euler(0f, 0f, -35f), 0f, 0.95f);
                // Kenar çerçevesi
                AddPart(filmRoot, PrimitiveType.Cube, FilmEdge, new Vector3(s, t, 0.03f), new Vector3(0f, s * 0.5f, z), Quaternion.identity, 0f, 0.9f);
                AddPart(filmRoot, PrimitiveType.Cube, FilmEdge, new Vector3(s, t, 0.03f), new Vector3(0f, -s * 0.5f, z), Quaternion.identity, 0f, 0.9f);
                AddPart(filmRoot, PrimitiveType.Cube, FilmEdge, new Vector3(t, s, 0.03f), new Vector3(s * 0.5f, 0f, z), Quaternion.identity, 0f, 0.9f);
                AddPart(filmRoot, PrimitiveType.Cube, FilmEdge, new Vector3(t, s, 0.03f), new Vector3(-s * 0.5f, 0f, z), Quaternion.identity, 0f, 0.9f);
                // Işık çizgisi (sol üst)
                AddPart(filmRoot, PrimitiveType.Cube, FilmShine, new Vector3(0.28f, 0.035f, 0.02f),
                    new Vector3(-0.2f, 0.27f, z - 0.03f), Quaternion.Euler(0f, 0f, -35f), 0f, 1f);
                if (animate && Application.isPlaying) StartCoroutine(GrowMold(filmRoot, 0.3f));
            }
            else
            {
                if (filmRoot == null) return;
                var root = filmRoot;
                filmRoot = null;
                if (animate && Application.isPlaying) StartCoroutine(TearFilm(root, 0.25f));
                else if (Application.isPlaying) Destroy(root.gameObject);
                else DestroyImmediate(root.gameObject);
            }
        }

        /// <summary>Film gerilir (genişler, yassılaşır) ve kopup kaybolur.</summary>
        static IEnumerator TearFilm(Transform root, float duration)
        {
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                if (!root) yield break;
                float k = t / duration;
                float grow = Mathf.Lerp(1f, 1.35f, k);
                root.localScale = new Vector3(grow, grow * (1f - k * k), 1f);
                root.localRotation = Quaternion.Euler(0f, 0f, 12f * k);
                yield return null;
            }
            if (root) Destroy(root.gameObject);
        }

        // ---------- Buz bloğu ----------

        // Buz küpü: parlak açık mavi çekirdek, ışık çizgileri; 2. kat çekirdeği saran kalın buz kabuğudur.
        // Kabuk kırılınca çekirdekte çatlak izi kalır.
        public static readonly Color IceCore = new Color(0.74f, 0.89f, 0.98f);
        static readonly Color IceShell = new Color(0.56f, 0.76f, 0.93f);
        static readonly Color IceCrack = new Color(0.42f, 0.60f, 0.80f);
        static readonly Color IceShine = new Color(1f, 1f, 1f);

        Transform iceShell;

        public bool IsIce { get; private set; }
        public int IceLayers { get; private set; }

        /// <summary>Taş yerine buz bloğu kurar (malzemesi yoktur).</summary>
        public void InitIce(Vector2Int gridPos, int layers, Material shadowMaterial = null)
        {
            Ingredient = null;
            Type = Board.Ice;
            Special = SpecialKind.None;
            GridPos = gridPos;
            IsIce = true;
            name = "Ice";

            visual = new GameObject("Visual").transform;
            visual.SetParent(transform, false);
            AddPart(visual, PrimitiveType.Cube, IceCore, new Vector3(0.78f, 0.78f, 0.4f), Vector3.zero, Quaternion.identity, 0f, 0.95f).name = "Core";
            AddPart(visual, PrimitiveType.Cube, IceShine, new Vector3(0.3f, 0.05f, 0.02f),
                new Vector3(-0.16f, 0.24f, -0.22f), Quaternion.Euler(0f, 0f, -35f), 0f, 1f);
            AddPart(visual, PrimitiveType.Cube, IceShine, new Vector3(0.12f, 0.04f, 0.02f),
                new Vector3(0.05f, 0.27f, -0.22f), Quaternion.Euler(0f, 0f, -35f), 0f, 1f);
            if (shadowMaterial != null)
                BlobShadow.Create(visual, shadowMaterial, SurfaceZ, new Vector2(0.06f, -0.12f), 1.05f);
            SetIceLayers(layers, animate: false);
        }

        /// <summary>Kat sayısını günceller. animate: kabuk kırılırken dağılır, çekirdek sarsılır.</summary>
        public void SetIceLayers(int layers, bool animate)
        {
            if (!IsIce) return;
            int before = IceLayers;
            IceLayers = layers;

            if (layers >= 2 && iceShell == null)
            {
                iceShell = new GameObject("Shell").transform;
                iceShell.SetParent(visual, false);
                const float z = -0.25f, s = 0.92f, t = 0.14f;
                AddPart(iceShell, PrimitiveType.Cube, IceShell, new Vector3(s, t, 0.12f), new Vector3(0f, (s - t) * 0.5f, z), Quaternion.identity, 0f, 0.9f);
                AddPart(iceShell, PrimitiveType.Cube, IceShell, new Vector3(s, t, 0.12f), new Vector3(0f, -(s - t) * 0.5f, z), Quaternion.identity, 0f, 0.9f);
                AddPart(iceShell, PrimitiveType.Cube, IceShell, new Vector3(t, s, 0.12f), new Vector3((s - t) * 0.5f, 0f, z), Quaternion.identity, 0f, 0.9f);
                AddPart(iceShell, PrimitiveType.Cube, IceShell, new Vector3(t, s, 0.12f), new Vector3(-(s - t) * 0.5f, 0f, z), Quaternion.identity, 0f, 0.9f);
                // Çapraz buz bandı: iki katlı olduğu uzaktan da okunsun
                AddPart(iceShell, PrimitiveType.Cube, IceShell, new Vector3(s * 1.15f, 0.1f, 0.06f), new Vector3(0f, 0f, z - 0.02f), Quaternion.Euler(0f, 0f, 45f), 0f, 0.9f);
            }
            else if (layers < 2 && iceShell != null)
            {
                var root = iceShell;
                iceShell = null;
                if (animate && Application.isPlaying) StartCoroutine(PuffMold(root, 0.25f));
                else if (Application.isPlaying) Destroy(root.gameObject);
                else DestroyImmediate(root.gameObject);
            }

            if (layers == 1 && before >= 2)
            {
                // Çatlak izi
                AddPart(visual, PrimitiveType.Cube, IceCrack, new Vector3(0.42f, 0.035f, 0.02f),
                    new Vector3(0.06f, -0.04f, -0.21f), Quaternion.Euler(0f, 0f, 58f), 0f, 0.5f).name = "Crack";
                AddPart(visual, PrimitiveType.Cube, IceCrack, new Vector3(0.24f, 0.03f, 0.02f),
                    new Vector3(-0.08f, -0.12f, -0.21f), Quaternion.Euler(0f, 0f, -20f), 0f, 0.5f).name = "Crack";
                if (animate && Application.isPlaying) StartCoroutine(Shake(0.2f));
            }
        }

        // ---------- Taşan tencere ----------

        // Döküm tencere: koyu gövde, iki kulp, üstünde kabaran beyaz köpük ve önünde taşmaya kalan hamle sayısı.
        // Güçlendirici Tencere (kırmızı kapak, malzeme renginde) ile karışmasın diye koyu ve köpüklü.
        public static readonly Color PotBody = new Color(0.27f, 0.29f, 0.33f);
        static readonly Color PotRim = new Color(0.42f, 0.45f, 0.50f);
        public static readonly Color PotFoam = new Color(0.98f, 0.96f, 0.90f);
        static readonly Color PotWarn = new Color(0.95f, 0.30f, 0.18f);

        TMPro.TextMeshPro potLabel;
        Transform potFoam;

        public bool IsPot { get; private set; }
        public int PotTimer { get; private set; }

        /// <summary>Taş yerine tencere kurar (malzemesi yoktur).</summary>
        public void InitPot(Vector2Int gridPos, int timer, Material shadowMaterial = null)
        {
            Ingredient = null;
            Type = Board.Pot;
            Special = SpecialKind.None;
            GridPos = gridPos;
            IsPot = true;
            name = "Pot";

            visual = new GameObject("Visual").transform;
            visual.SetParent(transform, false);
            // Gövde (önden bakınca yuvarlatılmış kare), ağız kenarı ve kulplar
            AddPart(visual, PrimitiveType.Cube, PotBody, new Vector3(0.74f, 0.72f, 0.4f), new Vector3(0f, -0.08f, 0f), Quaternion.identity, 0.6f, 0.6f).name = "Body";
            AddPart(visual, PrimitiveType.Cube, PotRim, new Vector3(0.86f, 0.1f, 0.42f), new Vector3(0f, 0.28f, 0f), Quaternion.identity, 0.7f, 0.7f).name = "Rim";
            AddPart(visual, PrimitiveType.Cube, PotRim, new Vector3(0.12f, 0.12f, 0.2f), new Vector3(-0.44f, 0.12f, 0f), Quaternion.identity, 0.7f, 0.7f);
            AddPart(visual, PrimitiveType.Cube, PotRim, new Vector3(0.12f, 0.12f, 0.2f), new Vector3(0.44f, 0.12f, 0f), Quaternion.identity, 0.7f, 0.7f);
            // Kabaran köpük: ağzın üstünde dört top; sayaç azaldıkça büyür, taşınca fışkırır
            potFoam = new GameObject("Foam").transform;
            potFoam.SetParent(visual, false);
            potFoam.localPosition = new Vector3(0f, 0.33f, -0.05f);
            AddPart(potFoam, PrimitiveType.Sphere, PotFoam, new Vector3(0.36f, 0.28f, 0.32f), new Vector3(-0.22f, 0f, 0f), Quaternion.identity);
            AddPart(potFoam, PrimitiveType.Sphere, PotFoam, new Vector3(0.44f, 0.32f, 0.34f), new Vector3(0f, 0.03f, 0f), Quaternion.identity);
            AddPart(potFoam, PrimitiveType.Sphere, PotFoam, new Vector3(0.34f, 0.26f, 0.3f), new Vector3(0.23f, 0f, 0f), Quaternion.identity);
            // Kenardan sarkan damla: köpüğün taşmak üzere olduğu okunsun
            AddPart(potFoam, PrimitiveType.Sphere, PotFoam, new Vector3(0.14f, 0.2f, 0.14f), new Vector3(0.3f, -0.12f, -0.12f), Quaternion.identity);

            var labelGo = new GameObject("Timer");
            labelGo.transform.SetParent(visual, false);
            labelGo.transform.localPosition = new Vector3(0f, -0.1f, -0.22f);
            potLabel = labelGo.AddComponent<TMPro.TextMeshPro>();
            potLabel.alignment = TMPro.TextAlignmentOptions.Center;
            potLabel.fontSize = 4.6f;
            potLabel.fontStyle = TMPro.FontStyles.Bold;
            potLabel.rectTransform.sizeDelta = new Vector2(0.7f, 0.5f);
            potLabel.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            potLabel.outlineWidth = 0.22f;

            if (shadowMaterial != null)
                BlobShadow.Create(visual, shadowMaterial, SurfaceZ, new Vector2(0.06f, -0.12f), 1.05f);
            SetPotTimer(timer);
        }

        /// <summary>Sayacı günceller; az kalınca sayı kırmızılaşır ve köpük kabarır.</summary>
        public void SetPotTimer(int timer)
        {
            if (!IsPot) return;
            PotTimer = timer;
            if (potLabel != null)
            {
                potLabel.text = timer.ToString();
                SetPotLabelColor(timer <= 2);
            }
            if (potFoam != null)
                potFoam.localScale = Vector3.one * PotFoamScale(timer);
        }

        /// <summary>Köpük sayaç azaldıkça kabarır: 5+ hamlede normal, son hamlede en büyük.</summary>
        static float PotFoamScale(int timer) =>
            timer <= 1 ? 1.5f : timer == 2 ? 1.3f : timer == 3 ? 1.15f : timer == 4 ? 1.05f : 1f;

        /// <summary>Normalde beyaz sayı koyu çizgili; uyarıda kırmızı sayı beyaz çizgili (koyu gövdede okunsun).</summary>
        void SetPotLabelColor(bool warn)
        {
            potLabel.color = warn ? PotWarn : Color.white;
            potLabel.outlineColor = warn ? (Color32)Color.white : (Color32)new Color(0.12f, 0.12f, 0.14f);
        }

        /// <summary>Taşma: köpük fışkırır, tencere sarsılır, kısa süre "−3" yazar, sonra sayaç geri gelir.</summary>
        public void PlayPotOverflow(int penalty)
        {
            if (!IsPot || !Application.isPlaying) return;
            StartCoroutine(PotOverflowRoutine(penalty));
        }

        IEnumerator PotOverflowRoutine(int penalty)
        {
            int timer = PotTimer;
            if (potLabel != null)
            {
                potLabel.text = $"-{penalty}"; // düz tire: fontta U+2212 yok
                SetPotLabelColor(warn: true);
            }
            StartCoroutine(Shake(0.35f));
            const float duration = 0.5f;
            float from = PotFoamScale(1), to = PotFoamScale(timer);
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                if (!this) yield break;
                float k = t / duration;
                // Fışkırır, sonra yeni sayacın köpük boyuna iner
                if (potFoam != null) potFoam.localScale = Vector3.one * (Mathf.Lerp(from, to, k) + Mathf.Sin(k * Mathf.PI) * 0.9f);
                yield return null;
            }
            if (!this) yield break;
            yield return new WaitForSeconds(0.3f);
            if (this && PotTimer == timer) SetPotTimer(timer);
        }

        IEnumerator Shake(float duration)
        {
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                if (!this) yield break;
                visual.localPosition = new Vector3(Mathf.Sin(t * 90f) * 0.05f * (1f - t / duration), 0f, 0f);
                yield return null;
            }
            if (this) visual.localPosition = Vector3.zero;
        }

        // ---------- Animasyonlar ----------
        // Not: taş bir animasyonun ortasında yok edilebilir (ör. güçlendiriciye dönüşüm);
        // her beklemeden sonra "if (!this) yield break;" animasyonu güvenle bitirir.

        /// <summary>Yumuşak (ease-out) hareket; takas için.</summary>
        public IEnumerator MoveTo(Vector3 localTarget, float duration)
        {
            Vector3 start = transform.localPosition;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                float k = 1f - (1f - t / duration) * (1f - t / duration);
                transform.localPosition = Vector3.LerpUnclamped(start, localTarget, k);
                yield return null;
                if (!this) yield break;
            }
            transform.localPosition = localTarget;
        }

        /// <summary>
        /// Hızlanarak düşme + yere değince küçük squash. revealBelowY verilirse taş, bu yerel
        /// yüksekliğin altına inene kadar görünmez; çizgiyi geçerken büyüyerek belirir
        /// (tahtanın üstünden doğan taşlar tahta dışında görünmesin).
        /// </summary>
        public IEnumerator FallTo(Vector3 localTarget, float speed, float revealBelowY = float.PositiveInfinity)
        {
            const float revealDistance = 0.6f;
            Vector3 start = transform.localPosition;
            float duration = Mathf.Max(0.05f, Vector3.Distance(start, localTarget) / speed);
            bool masked = !float.IsPositiveInfinity(revealBelowY);
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                transform.localPosition = Vector3.LerpUnclamped(start, localTarget, k * k);
                if (masked)
                    visual.localScale = Vector3.one * Mathf.Clamp01((revealBelowY - transform.localPosition.y + 0.5f) / revealDistance);
                yield return null;
                if (!this) yield break;
            }
            transform.localPosition = localTarget;
            visual.localScale = Vector3.one;
            yield return Squash(new Vector3(1.12f, 0.82f, 1.12f), 0.1f);
        }

        /// <summary>Eşleşmede büyüyüp kaybolma (GDD: squash & stretch ile patlama), sonra yok olur.</summary>
        public IEnumerator Pop(float duration, float delay = 0f)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            if (!this) yield break;
            float grow = duration * 0.4f;
            for (float t = 0; t < grow; t += Time.deltaTime)
            {
                visual.localScale = Vector3.one * Mathf.Lerp(1f, 1.25f, t / grow);
                yield return null;
                if (!this) yield break;
            }
            float shrink = duration - grow;
            for (float t = 0; t < shrink; t += Time.deltaTime)
            {
                visual.localScale = Vector3.one * Mathf.Lerp(1.25f, 0f, t / shrink);
                yield return null;
                if (!this) yield break;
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
                if (!this) yield break;
            }
            visual.localScale = Vector3.one;
        }

        /// <summary>İpucu: görsel, verilen yöne doğru iki kez hafifçe dürtülür (konum değişmez).</summary>
        public IEnumerator Nudge(Vector3 localDirection, float distance = 0.18f, float duration = 0.6f)
        {
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                if (!this) yield break;
                // İki tepe: sin(2π·k) pozitif yarılar
                float k = t / duration;
                float wave = Mathf.Max(0f, Mathf.Sin(k * Mathf.PI * 4f));
                visual.localPosition = localDirection * (wave * distance);
                yield return null;
            }
            if (this) visual.localPosition = Vector3.zero;
        }

        /// <summary>İpucu dürtmesi yarıda kesilince görseli yerine oturtur.</summary>
        public void ResetVisualOffset()
        {
            if (this && visual != null) visual.localPosition = Vector3.zero;
        }

        IEnumerator Squash(Vector3 squashScale, float duration)
        {
            float half = duration * 0.5f;
            for (float t = 0; t < half; t += Time.deltaTime)
            {
                visual.localScale = Vector3.Lerp(Vector3.one, squashScale, t / half);
                yield return null;
                if (!this) yield break;
            }
            for (float t = 0; t < half; t += Time.deltaTime)
            {
                visual.localScale = Vector3.Lerp(squashScale, Vector3.one, t / half);
                yield return null;
                if (!this) yield break;
            }
            visual.localScale = Vector3.one;
        }
    }
}
