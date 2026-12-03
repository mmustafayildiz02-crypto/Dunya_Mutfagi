using System.Collections.Generic;
using DunyaMutfagi.Data;
using DunyaMutfagi.Menu;
using NUnit.Framework;
using UnityEngine;

namespace DunyaMutfagi.Tests
{
    /// <summary>"Devam" ile menüye dönüşte nereye gidileceği.</summary>
    public class JourneyPlannerTests
    {
        readonly List<Object> created = new List<Object>();
        WorldData world;
        LevelData a1, a2, b1, c1, d1;
        HashSet<LevelData> done;

        LevelData Level(string id)
        {
            var level = ScriptableObject.CreateInstance<LevelData>();
            level.id = id;
            created.Add(level);
            return level;
        }

        static WorldData.Country Country(string name, params LevelData[] levels)
        {
            var country = new WorldData.Country { name = name };
            foreach (var l in levels) country.dishes.Add(new WorldData.Dish { name = l.id, level = l });
            return country;
        }

        [SetUp]
        public void SetUp()
        {
            a1 = Level("a1"); a2 = Level("a2"); b1 = Level("b1"); c1 = Level("c1"); d1 = Level("d1");
            world = ScriptableObject.CreateInstance<WorldData>();
            created.Add(world);
            // Kıta 0: A, B — Kıta 1: boş — Kıta 2: C, D
            world.continents.Add(new WorldData.Continent { name = "K0", countries = { Country("A", a1, a2), Country("B", b1) } });
            world.continents.Add(new WorldData.Continent { name = "K1" });
            world.continents.Add(new WorldData.Continent { name = "K2", countries = { Country("C", c1), Country("D", d1) } });
            done = new HashSet<LevelData>();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in created) Object.DestroyImmediate(o);
            created.Clear();
        }

        JourneyPlanner.Plan Decide(LevelData last) => JourneyPlanner.Decide(world, last, done.Contains);

        [Test]
        public void UnfinishedCountry_ShowsItsDishList()
        {
            done.Add(a1);
            var plan = Decide(a1);
            Assert.AreEqual(JourneyPlanner.Kind.ShowCountry, plan.kind);
            Assert.AreEqual(0, plan.to.continent);
            Assert.AreEqual(0, plan.to.country);
        }

        [Test]
        public void LostLevel_InUnfinishedCountry_ShowsItsDishList()
        {
            Assert.AreEqual(JourneyPlanner.Kind.ShowCountry, Decide(a1).kind);
        }

        [Test]
        public void FinishedCountry_FliesToNextCountry()
        {
            done.Add(a1); done.Add(a2);
            var plan = Decide(a2);
            Assert.AreEqual(JourneyPlanner.Kind.FlyToCountry, plan.kind);
            Assert.AreEqual("A", plan.from.Get(world).name);
            Assert.AreEqual("B", plan.to.Get(world).name);
        }

        [Test]
        public void Flight_CrossesContinents_AndSkipsEmptyOnes()
        {
            done.Add(a1); done.Add(a2); done.Add(b1);
            var plan = Decide(b1);
            Assert.AreEqual(JourneyPlanner.Kind.FlyToCountry, plan.kind);
            Assert.AreEqual("C", plan.to.Get(world).name);
        }

        [Test]
        public void ReplayingOldCountry_FliesToFirstUnfinishedCountryAfterIt()
        {
            done.Add(a1); done.Add(a2); done.Add(b1);
            var plan = Decide(a1);
            Assert.AreEqual(JourneyPlanner.Kind.FlyToCountry, plan.kind);
            Assert.AreEqual("A", plan.from.Get(world).name);
            Assert.AreEqual("C", plan.to.Get(world).name);
        }

        [Test]
        public void EverythingFinished_GoesHome()
        {
            done.UnionWith(new[] { a1, a2, b1, c1, d1 });
            Assert.AreEqual(JourneyPlanner.Kind.Home, Decide(d1).kind);
        }

        [Test]
        public void UnknownOrMissingLevel_GoesHome()
        {
            Assert.AreEqual(JourneyPlanner.Kind.Home, Decide(null).kind);
            Assert.AreEqual(JourneyPlanner.Kind.Home, Decide(Level("yabanci")).kind);
        }

        [Test]
        public void RealWorld_EveryFinishedCountryFliesToTheNextInUnlockOrder()
        {
            WorldData asset = UnityEditor.AssetDatabase.LoadAssetAtPath<WorldData>("Assets/_Project/ScriptableObjects/World.asset");
            Assert.IsNotNull(asset);
            var order = new List<WorldData.Country>(asset.CountriesInOrder());
            var finished = new HashSet<LevelData>();
            for (int i = 0; i < order.Count; i++)
            {
                foreach (var d in order[i].dishes) if (d.level != null) finished.Add(d.level);
                var plan = JourneyPlanner.Decide(asset, order[i].dishes[order[i].dishes.Count - 1].level, finished.Contains);
                if (i == order.Count - 1) Assert.AreEqual(JourneyPlanner.Kind.Home, plan.kind);
                else
                {
                    Assert.AreEqual(JourneyPlanner.Kind.FlyToCountry, plan.kind, order[i].name);
                    Assert.AreSame(order[i + 1], plan.to.Get(asset), order[i].name);
                }
            }
        }
    }
}
