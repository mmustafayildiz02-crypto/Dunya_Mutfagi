using System.Collections.Generic;
using DunyaMutfagi.Core;
using NUnit.Framework;
using UnityEngine;
using static DunyaMutfagi.Tests.BoardTestUtil;

namespace DunyaMutfagi.Tests
{
    /// <summary>Küf engeli: eşleşme/takas engeli, temizleme, yayılma, düşme ve karıştırma.</summary>
    public class MoldTests
    {
        static Vector2Int V(int x, int y) => new Vector2Int(x, y);

        [Test]
        public void MoldyTile_BreaksMatches()
        {
            var b = NoMatchBoard();
            b[0, 0] = 1; b[1, 0] = 1; b[2, 0] = 1;
            Assert.AreEqual(1, MatchFinder.FindAll(b).Count);

            b.SetMold(V(1, 0), true);
            Assert.IsEmpty(MatchFinder.FindAll(b));
            Assert.IsFalse(MatchFinder.HasMatchAt(b, V(0, 0)));
        }

        [Test]
        public void MoldyTile_CannotBeSwapped()
        {
            var b = NoMatchBoard();
            // (2,1)'deki 1, (2,0)'a kayınca 1-1-1 olur
            b[0, 0] = 1; b[1, 0] = 1; b[2, 0] = 0; b[2, 1] = 1;
            Assert.IsTrue(b.IsValidSwap(V(2, 1), V(2, 0)));

            b.SetMold(V(2, 1), true);
            Assert.IsFalse(b.IsValidSwap(V(2, 1), V(2, 0)));
        }

        [Test]
        public void PoppingNeighbour_CleansMold_AndMoldyTileDoesNotPop()
        {
            var b = NoMatchBoard();
            b.SetMold(V(3, 3), true);
            b.SetMold(V(6, 6), true);
            var cells = new HashSet<Vector2Int> { V(3, 4), V(4, 4), V(5, 4) };

            var cleaned = MoldRules.ExtractAndClean(b, cells);

            CollectionAssert.AreEquivalent(new[] { V(3, 3) }, cleaned);
            Assert.IsFalse(b.IsMoldy(V(3, 3)));
            Assert.IsTrue(b.IsMoldy(V(6, 6)), "Uzaktaki küf temizlenmez");
            Assert.AreEqual(3, cells.Count, "Patlayan taşlar değişmez");
        }

        [Test]
        public void BlastOverMoldyTile_CleansItWithoutPoppingIt()
        {
            var b = NoMatchBoard();
            b.SetMold(V(2, 2), true);
            var cells = new HashSet<Vector2Int> { V(1, 2), V(2, 2), V(3, 2) }; // ör. bıçak satırı

            var cleaned = MoldRules.ExtractAndClean(b, cells);

            Assert.IsTrue(cleaned.Contains(V(2, 2)));
            Assert.IsFalse(cells.Contains(V(2, 2)), "Küflü taş patlamaz, normale döner");
            Assert.IsFalse(b.IsMoldy(V(2, 2)));
        }

        [Test]
        public void Mold_SpreadsOnlyAfterEnoughMovesWithoutCleaning()
        {
            var b = NoMatchBoard();
            b.SetMold(V(4, 4), true);
            var rng = new System.Random(3);
            int counter = 0;

            Assert.IsNull(MoldRules.AfterMove(b, false, ref counter, 2, 10, rng), "1. temizlemesiz hamle: yayılmaz");
            var spread = MoldRules.AfterMove(b, false, ref counter, 2, 10, rng);
            Assert.IsTrue(spread.HasValue, "2. temizlemesiz hamle: yayılır");
            Assert.AreEqual(1, (spread.Value - V(4, 4)).sqrMagnitude, "Komşuya yayılır");
            Assert.AreEqual(2, b.MoldCount);
        }

        [Test]
        public void CleaningMold_ResetsSpreadCounter()
        {
            var b = NoMatchBoard();
            b.SetMold(V(4, 4), true);
            var rng = new System.Random(3);
            int counter = 0;

            MoldRules.AfterMove(b, false, ref counter, 2, 10, rng);
            MoldRules.AfterMove(b, true, ref counter, 2, 10, rng);
            Assert.IsNull(MoldRules.AfterMove(b, false, ref counter, 2, 10, rng));
            Assert.AreEqual(1, b.MoldCount);
        }

        [Test]
        public void Mold_NeverExceedsMax_AndSkipsSpecials()
        {
            var b = NoMatchBoard();
            b.SetMold(V(0, 0), true);
            b.SetSpecial(V(1, 0), SpecialKind.Pot);
            PutHat(b, V(0, 1));
            // (0,0)'ın iki komşusu da uygun değil: yayılacak yer yok
            Assert.IsNull(MoldRules.Spread(b, new System.Random(1)));

            var b2 = NoMatchBoard();
            b2.SetMold(V(4, 4), true);
            int counter = 0;
            var rng = new System.Random(5);
            for (int i = 0; i < 100; i++) MoldRules.AfterMove(b2, false, ref counter, 1, 6, rng);
            Assert.AreEqual(6, b2.MoldCount);
        }

        [Test]
        public void Mold_FallsWithItsTile()
        {
            var b = NoMatchBoard();
            b.SetMold(V(2, 5), true);
            b.ClearCell(V(2, 1));
            b.Collapse();
            Assert.IsTrue(b.IsMoldy(V(2, 4)));
            Assert.IsFalse(b.IsMoldy(V(2, 5)));
        }

        [Test]
        public void Seed_PlacesMoldOnBottomHalf_AndFillPlayableKeepsIt([Values(1, 7, 99)] int seed)
        {
            var rng = new System.Random(seed);
            var b = new Board(8, 8);
            b.FillWithoutMatches(5, rng);
            var seeded = MoldRules.Seed(b, 4, rng);
            Assert.AreEqual(4, seeded.Count);
            foreach (var p in seeded) Assert.Less(p.y, 4);

            MoldRules.FillPlayable(b, 5, rng); // karıştırma
            Assert.AreEqual(4, b.MoldCount);
            foreach (var p in seeded) Assert.IsTrue(b.IsMoldy(p));
            Assert.IsTrue(b.HasPossibleMove());
            Assert.IsEmpty(MatchFinder.FindAll(b));
        }

        [Test]
        public void World_ObstaclesFollowCountryPlan()
        {
            // Karar (2026-12-03): Türkiye engelsiz; Fas küf, Meksika buz (ülkenin 1. yemeği engelsiz)
            var world = UnityEditor.AssetDatabase.LoadAssetAtPath<Data.WorldData>("Assets/_Project/ScriptableObjects/World.asset");
            int checkedLevels = 0;
            foreach (var country in world.CountriesInOrder())
                for (int i = 0; i < country.dishes.Count; i++)
                {
                    var level = country.dishes[i].level;
                    if (level == null) continue;
                    if (level.id.StartsWith("TR_"))
                        Assert.IsFalse(level.HasMold || level.HasDirt || level.HasFilm || level.HasIce, $"{level.id}: Türkiye engelsiz olmalı");
                    else if (level.id.StartsWith("MA_"))
                        Assert.AreEqual(i > 0, level.HasMold, $"{level.id}: Fas'ta küf 2. yemekten başlar");
                    else if (level.id.StartsWith("MX_"))
                    {
                        Assert.IsFalse(level.HasMold, $"{level.id}: Meksika'da küf olmamalı");
                        Assert.AreEqual(i > 0, level.HasIce, $"{level.id}: Meksika'da buz 2. yemekten başlar");
                    }
                    else if (level.id.StartsWith("AR_"))
                    {
                        Assert.IsFalse(level.HasMold, $"{level.id}: Arjantin'de küf olmamalı");
                        Assert.AreEqual(i > 0, level.HasPot, $"{level.id}: Arjantin'de tencere 2. yemekten başlar");
                    }
                    else continue;
                    checkedLevels++;
                }
            Assert.AreEqual(12, checkedLevels);
        }

        [Test]
        public void HatTarget_IgnoresMoldyTiles()
        {
            var b = NoMatchBoard();
            // tip 0 en yaygın olsun, ama hepsi küflü
            foreach (var p in b.AllCells())
                if (b[p] == 0) b.SetMold(p, true);
            Assert.AreNotEqual(0, SpecialResolver.MostCommonType(b));
        }
    }
}
