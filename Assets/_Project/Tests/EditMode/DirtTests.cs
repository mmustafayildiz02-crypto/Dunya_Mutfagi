using System.Collections.Generic;
using System.Linq;
using DunyaMutfagi.Core;
using NUnit.Framework;
using UnityEngine;
using static DunyaMutfagi.Tests.BoardTestUtil;

namespace DunyaMutfagi.Tests
{
    /// <summary>Kirli tezgâh engeli: desenler, temizleme, lekenin zeminde kalması.</summary>
    public class DirtTests
    {
        static Vector2Int V(int x, int y) => new Vector2Int(x, y);

        [TestCase(CellPattern.None, 0)]
        [TestCase(CellPattern.CenterStrip, 8)]
        [TestCase(CellPattern.CenterBlock, 16)]
        [TestCase(CellPattern.BottomStrip, 16)]
        [TestCase(CellPattern.Corners, 16)]
        public void Patterns_HaveExpectedSizeOn8x8(CellPattern pattern, int expected)
        {
            var cells = CellPatterns.Cells(pattern, 8, 8);
            Assert.AreEqual(expected, cells.Count);
            Assert.AreEqual(expected, cells.Distinct().Count(), "tekrar eden hücre yok");
            Assert.IsTrue(cells.All(p => p.x >= 0 && p.y >= 0 && p.x < 8 && p.y < 8));
        }

        [Test]
        public void CenterPatterns_AreCentred()
        {
            CollectionAssert.AreEquivalent(
                new[] { V(2, 3), V(3, 3), V(4, 3), V(5, 3), V(2, 4), V(3, 4), V(4, 4), V(5, 4) },
                CellPatterns.Cells(CellPattern.CenterStrip, 8, 8));
            Assert.IsTrue(CellPatterns.Cells(CellPattern.CenterBlock, 8, 8).All(p => p.x >= 2 && p.x <= 5 && p.y >= 2 && p.y <= 5));
        }

        [Test]
        public void Patterns_StayInsideSmallBoards()
        {
            foreach (CellPattern pattern in System.Enum.GetValues(typeof(CellPattern)))
                Assert.IsTrue(CellPatterns.Cells(pattern, 3, 3).All(p => p.x >= 0 && p.y >= 0 && p.x < 3 && p.y < 3), pattern.ToString());
        }

        [Test]
        public void Apply_MarksBoard_AndReplacesOldDirt()
        {
            var b = NoMatchBoard();
            b.SetDirty(V(0, 7), true);
            Assert.AreEqual(8, DirtRules.Apply(b, CellPattern.CenterStrip));
            Assert.AreEqual(8, b.DirtCount);
            Assert.IsFalse(b.IsDirty(V(0, 7)));
            Assert.IsTrue(b.IsDirty(V(3, 3)));
        }

        [Test]
        public void Clean_RemovesDirtOnlyUnderPoppedCells()
        {
            var b = NoMatchBoard();
            DirtRules.Apply(b, CellPattern.CenterStrip);
            var cleaned = DirtRules.Clean(b, new[] { V(2, 3), V(3, 3), V(0, 0) });
            CollectionAssert.AreEquivalent(new[] { V(2, 3), V(3, 3) }, cleaned);
            Assert.AreEqual(6, b.DirtCount);

            Assert.IsEmpty(DirtRules.Clean(b, new[] { V(2, 3) }), "tek kat: ikinci patlama bir şey temizlemez");
        }

        [Test]
        public void Dirt_DoesNotAffectMatchingOrSwaps()
        {
            var b = NoMatchBoard();
            b[0, 0] = 1; b[1, 0] = 1; b[2, 0] = 0; b[2, 1] = 1;
            b.SetDirty(V(2, 0), true);
            b.SetDirty(V(2, 1), true);
            Assert.IsTrue(b.IsValidSwap(V(2, 1), V(2, 0)));
        }

        [Test]
        public void Dirt_StaysInPlace_WhenTilesMoveOrClear()
        {
            var b = NoMatchBoard();
            b.SetDirty(V(4, 0), true);

            b.Swap(V(4, 0), V(4, 1));
            Assert.IsTrue(b.IsDirty(V(4, 0)) && !b.IsDirty(V(4, 1)), "takas lekeyi taşımaz");

            b.ClearCell(V(4, 0));
            Assert.IsTrue(b.IsDirty(V(4, 0)), "taşın patlaması tek başına lekeyi silmez (DirtRules.Clean siler)");

            b.Collapse();
            Assert.IsTrue(b.IsDirty(V(4, 0)) && b.DirtCount == 1, "düşen taşlar lekeyi taşımaz");

            b.FillWithoutMatches(4, new System.Random(1));
            Assert.IsTrue(b.IsDirty(V(4, 0)), "karıştırma lekeyi silmez");

            b.Clear();
            Assert.AreEqual(0, b.DirtCount, "tahtayı sıfırlama lekeyi de siler");
        }

        [Test]
        public void PowerUpArea_CleansDirt()
        {
            var b = NoMatchBoard();
            DirtRules.Apply(b, CellPattern.BottomStrip);
            b.SetSpecial(V(1, 0), SpecialKind.KnifeHorizontal);
            var cells = new HashSet<Vector2Int> { V(1, 0) };
            SpecialResolver.Expand(b, cells, new HashSet<Vector2Int>(), new HashSet<Vector2Int>());

            Assert.AreEqual(8, DirtRules.Clean(b, cells).Count, "bıçak bütün satırı temizler");
            Assert.AreEqual(8, b.DirtCount, "ikinci satır kalır");
        }

        [Test]
        public void HintFinder_PrefersMoveThatCleansDirt()
        {
            var b = NoMatchBoard();
            // A: alt satırda (2,1)→(2,0) 1-1-1 yapar
            b[0, 0] = 1; b[1, 0] = 1; b[2, 1] = 1;
            // B: üst satırda (2,6)→(2,7) 1-1-1 yapar
            b[0, 7] = 1; b[1, 7] = 1; b[2, 6] = 1; b[3, 7] = 3;
            Assert.IsTrue(b.IsValidSwap(V(2, 1), V(2, 0)) && b.IsValidSwap(V(2, 6), V(2, 7)));

            Assert.IsTrue(HintFinder.TryFindBestMove(b, null, out var a0, out var b0));
            Assert.IsFalse(IsPair(a0, b0, V(2, 6), V(2, 7)), "lekesiz tahtada B öne çıkmamalı (deneme anlamlı olsun)");

            b.SetDirty(V(0, 7), true); b.SetDirty(V(1, 7), true); b.SetDirty(V(2, 7), true);
            Assert.IsTrue(HintFinder.TryFindBestMove(b, null, out var a1, out var b1));
            Assert.IsTrue(IsPair(a1, b1, V(2, 6), V(2, 7)), "lekeyi temizleyen hamle seçilmeli");
        }

        static bool IsPair(Vector2Int a, Vector2Int b, Vector2Int x, Vector2Int y) => (a == x && b == y) || (a == y && b == x);

        [Test]
        public void Simulator_RequiresCleaningAllDirt()
        {
            var level = UnityEditor.AssetDatabase.FindAssets("t:LevelData")
                .Select(g => UnityEditor.AssetDatabase.LoadAssetAtPath<Data.LevelData>(UnityEditor.AssetDatabase.GUIDToAssetPath(g)))
                .First(l => l.id == "TR_Manti");
            var dirty = Object.Instantiate(level);
            try
            {
                dirty.dirtPattern = CellPattern.Corners;
                var plain = new EditorTools.BalanceSimulator(level).Run(40, expert: true, seed: 3);
                var withDirt = new EditorTools.BalanceSimulator(dirty).Run(40, expert: true, seed: 3);
                Assert.That(withDirt.AverageMovesLeft, Is.LessThan(plain.AverageMovesLeft), "lekeler fazladan hamle istemeli");
                Assert.That(withDirt.WinRate, Is.LessThanOrEqualTo(plain.WinRate));
            }
            finally
            {
                Object.DestroyImmediate(dirty);
            }
        }

        [Test]
        public void MoldyTileOnDirt_KeepsDirt_WhenMoldIsExtractedFirst()
        {
            var b = NoMatchBoard();
            b.SetDirty(V(3, 3), true);
            b.SetMold(V(3, 3), true);
            var cells = new HashSet<Vector2Int> { V(3, 3), V(3, 4) };
            MoldRules.ExtractAndClean(b, cells);
            DirtRules.Clean(b, cells);
            Assert.IsTrue(b.IsDirty(V(3, 3)), "küflü taş patlamaz, altındaki leke kalır");
        }
    }
}
