using System.Collections.Generic;
using DunyaMutfagi.Core;
using DunyaMutfagi.Data;
using NUnit.Framework;
using UnityEngine;

namespace DunyaMutfagi.Tests
{
    /// <summary>Güçlendirici model yuvaları: prefab kullanımı, Tint boyaması, yer tutucuya düşme.</summary>
    public class PowerUpModelTests
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        readonly List<Object> created = new List<Object>();
        PowerUpLibrary library;
        IngredientData ingredient;
        GameObject model;

        [SetUp]
        public void SetUp()
        {
            library = Track(ScriptableObject.CreateInstance<PowerUpLibrary>());
            PowerUpLibrary.Override = library;

            ingredient = Track(ScriptableObject.CreateInstance<IngredientData>());
            ingredient.id = "test";
            ingredient.placeholderColor = Color.red;

            // Sahte model: "Tint" altında bir parça, dışında bir parça
            model = Track(new GameObject("TestModel"));
            var tint = new GameObject(PowerUpLibrary.TintChildName);
            tint.transform.SetParent(model.transform, false);
            Primitive("Tinted", tint.transform);
            Primitive("Plain", model.transform);
        }

        [TearDown]
        public void TearDown()
        {
            PowerUpLibrary.Override = null;
            foreach (var o in created) if (o != null) Object.DestroyImmediate(o);
            created.Clear();
        }

        [Test]
        public void KnifeSlot_UsesPrefab_RotatesVertical_AndTintsOnlyTintChild()
        {
            library.knife.prefab = model;
            var visual = MakeTile(SpecialKind.KnifeVertical);

            var instance = visual.Find("TestModel");
            Assert.IsNotNull(instance, "model kullanılmadı");
            Assert.That(instance.localEulerAngles.z, Is.EqualTo(90f).Within(0.01f), "dikey bıçak döndürülmeli");
            Assert.IsNotNull(visual.Find("IngredientBase"), "malzeme tabanı eklenmeli");
            Assert.IsNull(visual.Find("Knife"), "yer tutucu çizilmemeli");

            Assert.That(ColorOf(instance.Find("Tint/Tinted")), Is.EqualTo(Color.red));
            Assert.That(ColorOf(instance.Find("Plain")), Is.Not.EqualTo(Color.red));
        }

        [Test]
        public void PotSlot_WithoutIngredientBase_HasNoBase()
        {
            library.pot.prefab = model;
            library.pot.ingredientBase = false;
            var visual = MakeTile(SpecialKind.Pot);

            Assert.IsNotNull(visual.Find("TestModel"));
            Assert.IsNull(visual.Find("IngredientBase"));
        }

        [Test]
        public void HatSlot_IsNeverTintedOrBased()
        {
            library.hat.prefab = model;
            library.hat.ingredientBase = true; // şapkada yok sayılır
            var visual = MakeTile(SpecialKind.Hat, null);

            var instance = visual.Find("TestModel");
            Assert.IsNotNull(instance);
            Assert.IsNull(visual.Find("IngredientBase"));
            Assert.That(ColorOf(instance.Find("Tint/Tinted")), Is.Not.EqualTo(Color.red));
        }

        [Test]
        public void EmptySlot_FallsBackToPlaceholder()
        {
            var visual = MakeTile(SpecialKind.KnifeHorizontal);
            Assert.IsNotNull(visual.Find("Knife"), "yuva boşken yer tutucu bıçak çizilmeli");
            Assert.IsNull(visual.Find("IngredientBase"));
        }

        Transform MakeTile(SpecialKind kind) => MakeTile(kind, ingredient);

        Transform MakeTile(SpecialKind kind, IngredientData ing)
        {
            var go = Track(new GameObject("Tile"));
            var tile = go.AddComponent<Tile>();
            tile.Init(ing, ing != null ? 0 : Board.NoColor, kind, Vector2Int.zero);
            return go.transform.Find("Visual");
        }

        void Primitive(string name, Transform parent)
        {
            var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
            p.name = name;
            p.transform.SetParent(parent, false);
        }

        static Color ColorOf(Transform t)
        {
            var block = new MaterialPropertyBlock();
            t.GetComponent<Renderer>().GetPropertyBlock(block);
            return block.isEmpty ? Color.clear : block.GetColor(BaseColorId);
        }

        T Track<T>(T o) where T : Object { created.Add(o); return o; }
    }
}
