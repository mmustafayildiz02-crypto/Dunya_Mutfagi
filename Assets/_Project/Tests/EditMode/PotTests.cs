using System.Collections.Generic;
using System.Linq;
using DunyaMutfagi.Core;
using NUnit.Framework;
using UnityEngine;
using static DunyaMutfagi.Tests.BoardTestUtil;

namespace DunyaMutfagi.Tests
{
    /// <summary>Taşan tencere: taş yerine durur, kaydırılamaz, eşleşmez, düşer; yanında eşleşmeyle alınır, sayacı biterse taşar.</summary>
    public class PotTests
    {
        static Vector2Int V(int x, int y) => new Vector2Int(x, y);

        [Test]
        public void Patterns_PairAndQuad_AreSeparateSingleCells()
        {
            CollectionAssert.AreEquivalent(new[] { V(2, 4), V(5, 4) }, CellPatterns.Cells(CellPattern.Pair, 8, 8));
            CollectionAssert.AreEquivalent(new[] { V(2, 2), V(5, 2), V(2, 5), V(5, 5) }, CellPatterns.Cells(CellPattern.Quad, 8, 8));
        }

        [Test]
        public void Apply_PlacesPotsWithTimer_AndReplacesOldPots()
        {
            var b = NoMatchBoard();
            b.SetPot(V(0, 7), 4);
            Assert.AreEqual(4, PotRules.Apply(b, CellPattern.Quad, 5));
            Assert.AreEqual(4, b.PotCount);
            Assert.IsFalse(b.IsPot(V(0, 7)), "eski tencere silinir");
            Assert.AreEqual(5, b.PotTimer(V(2, 2)));
            Assert.AreEqual(0, PotRules.Apply(b, CellPattern.None, 5));
            Assert.AreEqual(0, b.PotCount);
        }

        [Test]
        public void Pot_CannotBeSwapped_AndDoesNotMatch()
        {
            var b = NoMatchBoard();
            b[0, 0] = 1; b[1, 0] = 1; b[2, 1] = 1;
            Assert.IsTrue(b.IsValidSwap(V(2, 1), V(2, 0)));

            b.SetPot(V(1, 0), 5);
            Assert.IsFalse(b.IsValidSwap(V(2, 1), V(2, 0)), "tencere eşleşmeye katılmaz");
            Assert.IsFalse(b.IsValidSwap(V(1, 0), V(1, 1)), "tencere kaydırılamaz");
            Assert.IsEmpty(MatchFinder.FindAll(b));
        }

        [Test]
        public void ExtractAndRemove_TakesAdjacentPotsOff_AndEmptiesCell()
        {
            var b = NoMatchBoard();
            b.SetPot(V(1, 1), 5);
            b.SetPot(V(6, 6), 5);
            var cells = new HashSet<Vector2Int> { V(0, 1), V(1, 0) };
            var removed = PotRules.ExtractAndRemove(b, cells);
            CollectionAssert.AreEquivalent(new[] { V(1, 1) }, removed);
            Assert.AreEqual(Board.Empty, b[V(1, 1)], "alınan tencerenin yeri boşalır");
            Assert.IsTrue(b.IsPot(V(6, 6)), "uzak tencere yerinde kalır");
        }

        [Test]
        public void PowerUpArea_RemovesPot_AndPotIsNotPopped()
        {
            var b = NoMatchBoard();
            b.SetPot(V(1, 6), 5);
            b.SetSpecial(V(1, 2), SpecialKind.KnifeVertical);
            var cells = new HashSet<Vector2Int> { V(1, 2) };
            SpecialResolver.Expand(b, cells, new HashSet<Vector2Int>(), new HashSet<Vector2Int>());
            var removed = PotRules.ExtractAndRemove(b, cells);
            CollectionAssert.AreEquivalent(new[] { V(1, 6) }, removed);
            Assert.IsFalse(cells.Contains(V(1, 6)), "tencere patlatılacak hücrelerden çıkar");
        }

        [Test]
        public void Tick_CountsDown_OverflowsAtZero_AndResets()
        {
            var b = NoMatchBoard();
            b.SetPot(V(2, 2), 2);
            b.SetPot(V(5, 5), 6);
            Assert.IsEmpty(PotRules.Tick(b, 6));
            Assert.AreEqual(1, b.PotTimer(V(2, 2)));
            Assert.AreEqual(5, b.PotTimer(V(5, 5)));

            CollectionAssert.AreEquivalent(new[] { V(2, 2) }, PotRules.Tick(b, 6));
            Assert.AreEqual(6, b.PotTimer(V(2, 2)), "taşan tencerenin sayacı başa döner");
            Assert.IsTrue(b.IsPot(V(2, 2)), "taşan tencere yerinde kalır");
        }

        [Test]
        public void Pot_FallsWithTimer_StaysOnShuffle_AndIsNotRefilled()
        {
            var b = NoMatchBoard();
            b.SetPot(V(4, 3), 4);
            b.ClearCell(V(4, 2));
            b.Collapse();
            Assert.IsTrue(b.IsPot(V(4, 2)) && !b.IsPot(V(4, 3)), "tencere düşer");
            Assert.AreEqual(4, b.PotTimer(V(4, 2)), "sayacı da düşer");

            b.Refill(4, new System.Random(1));
            Assert.AreEqual(1, b.PotCount, "yeni taşlar tencere olmaz");

            b.FillWithoutMatches(4, new System.Random(2));
            Assert.AreEqual(4, b.PotTimer(V(4, 2)), "karıştırma tencereyi yerinde bırakır");
            Assert.IsFalse(FilmRules.IsFree(b, V(4, 2)));
        }

        [Test]
        public void HintFinder_PrefersMoveThatRemovesPot()
        {
            var b = NoMatchBoard();
            b[0, 0] = 1; b[1, 0] = 1; b[2, 1] = 1;
            b[0, 7] = 1; b[1, 7] = 1; b[2, 6] = 1; b[3, 7] = 3;
            Assert.IsTrue(HintFinder.TryFindBestMove(b, null, out var a0, out var b0));
            Assert.IsFalse(IsPair(a0, b0, V(2, 6), V(2, 7)), "tenceresiz tahtada B öne çıkmamalı");

            b.SetPot(V(0, 6), 5); b.SetPot(V(1, 6), 5);
            Assert.IsTrue(HintFinder.TryFindBestMove(b, null, out var a1, out var b1));
            Assert.IsTrue(IsPair(a1, b1, V(2, 6), V(2, 7)), "tencereyi alan hamle seçilmeli");
        }

        static bool IsPair(Vector2Int a, Vector2Int b, Vector2Int x, Vector2Int y) => (a == x && b == y) || (a == y && b == x);

        [Test]
        public void Simulator_RequiresRemovingAllPots_AndOverflowCostsMoves()
        {
            var level = UnityEditor.AssetDatabase.FindAssets("t:LevelData")
                .Select(g => UnityEditor.AssetDatabase.LoadAssetAtPath<Data.LevelData>(UnityEditor.AssetDatabase.GUIDToAssetPath(g)))
                .First(l => l.id == "TR_Manti");
            var slow = Object.Instantiate(level);
            var fast = Object.Instantiate(level);
            try
            {
                slow.potPattern = fast.potPattern = CellPattern.Quad;
                slow.potTimer = 9;
                fast.potTimer = 3;
                var plain = new EditorTools.BalanceSimulator(level).Run(40, expert: true, seed: 3);
                var withSlow = new EditorTools.BalanceSimulator(slow).Run(40, expert: true, seed: 3);
                var withFast = new EditorTools.BalanceSimulator(fast).Run(40, expert: true, seed: 3);
                Assert.That(withSlow.AverageMovesLeft, Is.LessThan(plain.AverageMovesLeft), "tencere fazladan hamle istemeli");
                Assert.That(withFast.AverageMovesLeft, Is.LessThanOrEqualTo(withSlow.AverageMovesLeft), "kısa sayaç taşma cezasıyla daha zor olmalı");
            }
            finally
            {
                Object.DestroyImmediate(slow);
                Object.DestroyImmediate(fast);
            }
        }
    }
}
