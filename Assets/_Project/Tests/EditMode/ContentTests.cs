using System.Collections.Generic;
using System.Linq;
using DunyaMutfagi.Data;
using NUnit.Framework;
using UnityEditor;

namespace DunyaMutfagi.Tests
{
    /// <summary>
    /// İçerik doğrulaması: World.asset'e bağlı her seviye oynanabilir ve tutarlı mı?
    /// Yeni yemek eklenince kendiliğinden kapsanır.
    /// </summary>
    public class ContentTests
    {
        const string WorldPath = "Assets/_Project/ScriptableObjects/World.asset";

        static List<LevelData> WorldLevels()
        {
            var world = AssetDatabase.LoadAssetAtPath<WorldData>(WorldPath);
            Assert.IsNotNull(world, "World.asset bulunamadı");
            return world.continents
                .SelectMany(c => c.countries)
                .SelectMany(c => c.dishes)
                .Where(d => d.level != null)
                .Select(d => d.level)
                .ToList();
        }

        static IEnumerable<LevelData> AllLevels() =>
            AssetDatabase.FindAssets("t:LevelData")
                .Select(g => AssetDatabase.LoadAssetAtPath<LevelData>(AssetDatabase.GUIDToAssetPath(g)));

        [Test]
        public void LevelIds_AreUniqueAndSet()
        {
            var ids = AllLevels().Select(l => l.id).ToList();
            Assert.That(ids, Has.None.Null.And.None.Empty);
            Assert.That(ids, Is.Unique);
        }

        [Test]
        public void IngredientIds_AreUniqueAndSet()
        {
            var ids = AssetDatabase.FindAssets("t:IngredientData")
                .Select(g => AssetDatabase.LoadAssetAtPath<IngredientData>(AssetDatabase.GUIDToAssetPath(g)).id)
                .ToList();
            Assert.That(ids, Has.None.Null.And.None.Empty);
            Assert.That(ids, Is.Unique);
        }

        [Test]
        public void WorldLevels_ArePlayable()
        {
            var levels = WorldLevels();
            Assert.That(levels, Is.Not.Empty);
            foreach (var l in levels)
            {
                string n = l.id;
                Assert.That(l.ingredients.Count, Is.GreaterThanOrEqualTo(3), $"{n}: en az 3 taş türü");
                Assert.That(l.ingredients, Has.None.Null, $"{n}: boş taş");
                Assert.That(l.ingredients, Is.Unique, $"{n}: tekrar eden taş");
                Assert.That(l.goals, Is.Not.Empty, $"{n}: hedef yok");
                foreach (var g in l.goals)
                {
                    Assert.IsNotNull(g.ingredient, $"{n}: hedef malzemesi boş");
                    Assert.That(l.ingredients, Does.Contain(g.ingredient), $"{n}: hedef {g.ingredient.id} tahtaya düşmüyor");
                    Assert.That(g.amount, Is.GreaterThan(0), $"{n}: hedef adedi");
                }
                Assert.That(l.moves, Is.GreaterThan(0), $"{n}: hamle");
                Assert.That(l.history, Is.Not.Null.And.Not.Empty, $"{n}: Bilgi Kartı metni");
                Assert.That(l.keyIngredients, Is.Not.Empty, $"{n}: Bilgi Kartı malzemeleri");
            }
        }

        [Test]
        public void WorldDishes_HaveConsistentPlateLayers()
        {
            foreach (var l in WorldLevels())
            {
                string n = l.id;
                Assert.IsNotNull(l.dish, $"{n}: yemek (tabak) atanmamış");
                Assert.That(l.dish.layers, Is.Not.Empty, $"{n}: tabak katmanı yok");
                var goalIngredients = l.goals.Select(g => g.ingredient).ToList();
                foreach (var layer in l.dish.layers)
                {
                    Assert.IsNotNull(layer.prefab, $"{n}: '{layer.name}' katmanının prefab'ı boş");
                    if (layer.mode == DishData.LayerMode.OnWin) continue;
                    Assert.IsNotNull(layer.drivenBy, $"{n}: '{layer.name}' bir hedefe bağlı değil");
                    Assert.That(goalIngredients, Does.Contain(layer.drivenBy),
                        $"{n}: '{layer.name}' katmanını süren {layer.drivenBy.id} bir hedef değil");
                    if (layer.mode == DishData.LayerMode.CountUp)
                        Assert.That(layer.prefab.transform.childCount, Is.GreaterThan(0), $"{n}: CountUp katmanında parça yok");
                }
            }
        }
    }
}
