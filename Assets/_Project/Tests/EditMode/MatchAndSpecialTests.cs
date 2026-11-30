using System.Collections.Generic;
using DunyaMutfagi.Core;
using NUnit.Framework;
using UnityEngine;
using static DunyaMutfagi.Tests.BoardTestUtil;

namespace DunyaMutfagi.Tests
{
    public class MatchFinderTests
    {
        [Test]
        public void FindsHorizontalAndVerticalRuns()
        {
            var b = NoMatchBoard();
            for (int x = 0; x < 3; x++) b[x, 0] = 9;
            for (int y = 3; y < 7; y++) b[6, y] = 8;
            var matches = MatchFinder.FindAll(b);
            Assert.AreEqual(2, matches.Count);
            Assert.IsTrue(matches.Exists(m => m.Axis == MatchAxis.Horizontal && m.Length == 3 && m.Type == 9));
            Assert.IsTrue(matches.Exists(m => m.Axis == MatchAxis.Vertical && m.Length == 4 && m.Type == 8));
        }

        [Test]
        public void FiveInARow_IsOneMatchOfLengthFive()
        {
            var b = NoMatchBoard();
            for (int x = 1; x < 6; x++) b[x, 3] = 9;
            var matches = MatchFinder.FindAll(b);
            Assert.AreEqual(1, matches.Count);
            Assert.AreEqual(5, matches[0].Length);
        }

        [Test]
        public void Hats_NeverMatchEachOther()
        {
            var b = NoMatchBoard();
            for (int x = 0; x < 3; x++) PutHat(b, new Vector2Int(x, 2));
            Assert.IsEmpty(MatchFinder.FindAll(b));
            Assert.IsFalse(MatchFinder.HasMatchAt(b, new Vector2Int(1, 2)));
        }

        [Test]
        public void CollectCells_CountsIntersectionOnce()
        {
            var b = NoMatchBoard();
            for (int x = 0; x < 3; x++) b[x, 0] = 9;
            for (int y = 0; y < 3; y++) b[0, y] = 9;
            Assert.AreEqual(5, MatchFinder.CollectCells(MatchFinder.FindAll(b)).Count);
        }
    }

    public class SpecialResolverTests
    {
        static List<SpecialSpawn> Spawns(Board b, Vector2Int? moved = null) =>
            SpecialResolver.DetectSpawns(MatchFinder.FindAll(b), moved, null);

        [Test]
        public void FourInARow_MakesKnifeAlongTheLine_OnMovedCell()
        {
            var b = NoMatchBoard();
            for (int x = 0; x < 4; x++) b[x, 0] = 9;
            var s = Spawns(b, new Vector2Int(2, 0));
            Assert.AreEqual(1, s.Count);
            Assert.AreEqual(SpecialKind.KnifeHorizontal, s[0].Kind);
            Assert.AreEqual(new Vector2Int(2, 0), s[0].Position);
            Assert.AreEqual(9, s[0].Type);

            var v = NoMatchBoard();
            for (int y = 0; y < 4; y++) v[5, y] = 9;
            Assert.AreEqual(SpecialKind.KnifeVertical, Spawns(v)[0].Kind);
        }

        [Test]
        public void FiveInARow_MakesColorlessHat()
        {
            var b = NoMatchBoard();
            for (int x = 1; x < 6; x++) b[x, 3] = 9;
            var s = Spawns(b);
            Assert.AreEqual(SpecialKind.Hat, s[0].Kind);
            Assert.AreEqual(Board.NoColor, s[0].Type);
        }

        [Test]
        public void LAndTShapes_MakePotAtIntersection()
        {
            var l = NoMatchBoard();
            for (int x = 0; x < 3; x++) l[x, 0] = 9;
            for (int y = 0; y < 3; y++) l[0, y] = 9;
            var sl = Spawns(l);
            Assert.AreEqual(SpecialKind.Pot, sl[0].Kind);
            Assert.AreEqual(new Vector2Int(0, 0), sl[0].Position);

            var t = NoMatchBoard();
            for (int x = 2; x < 5; x++) t[x, 5] = 9;
            for (int y = 3; y < 6; y++) t[3, y] = 9;
            var st = Spawns(t);
            Assert.AreEqual(SpecialKind.Pot, st[0].Kind);
            Assert.AreEqual(new Vector2Int(3, 5), st[0].Position);
        }

        [Test]
        public void ThreeInARow_MakesNothing()
        {
            var b = NoMatchBoard();
            for (int x = 0; x < 3; x++) b[x, 7] = 9;
            Assert.IsEmpty(Spawns(b));
        }

        [Test]
        public void EffectAreas()
        {
            var b = NoMatchBoard();
            var p = new Vector2Int(3, 3);
            b.SetSpecial(p, SpecialKind.KnifeHorizontal);
            Assert.AreEqual(8, SpecialResolver.EffectArea(b, p).Count, "bıçak: satır");
            b.SetSpecial(p, SpecialKind.Pot);
            Assert.AreEqual(9, SpecialResolver.EffectArea(b, p).Count, "tencere: 3×3");
            var corner = new Vector2Int(0, 0);
            b.SetSpecial(corner, SpecialKind.Pot);
            Assert.AreEqual(4, SpecialResolver.EffectArea(b, corner).Count, "köşedeki tencere");
        }

        [Test]
        public void ComboAreas()
        {
            var b = NoMatchBoard();
            var c = new Vector2Int(3, 3);
            Assert.AreEqual(15, SpecialResolver.ComboArea(b, SpecialKind.KnifeHorizontal, SpecialKind.KnifeVertical, c).Count, "bıçak+bıçak");
            Assert.AreEqual(39, SpecialResolver.ComboArea(b, SpecialKind.KnifeVertical, SpecialKind.Pot, c).Count, "bıçak+tencere (GDD)");
            Assert.AreEqual(25, SpecialResolver.ComboArea(b, SpecialKind.Pot, SpecialKind.Pot, c).Count, "tencere+tencere");
        }

        [Test]
        public void Expand_ChainsSpecials_AndSkipsProtectedCells()
        {
            var b = NoMatchBoard();
            b.SetSpecial(new Vector2Int(1, 0), SpecialKind.KnifeHorizontal);
            b.SetSpecial(new Vector2Int(6, 0), SpecialKind.Pot);

            var cells = new HashSet<Vector2Int> { new Vector2Int(1, 0) };
            var order = SpecialResolver.Expand(b, cells, new HashSet<Vector2Int>(), new HashSet<Vector2Int>());
            Assert.AreEqual(2, order.Count, "bıçak tencereyi tetikler");
            Assert.AreEqual(11, cells.Count, "8 satır + tencerenin üst sırası 3");

            var cells2 = new HashSet<Vector2Int> { new Vector2Int(1, 0) };
            SpecialResolver.Expand(b, cells2, new HashSet<Vector2Int> { new Vector2Int(4, 0) }, new HashSet<Vector2Int>());
            Assert.IsFalse(cells2.Contains(new Vector2Int(4, 0)));
        }

        [Test]
        public void HintFinder_PrefersSpecialCreatingMove()
        {
            var b = NoMatchBoard();
            // Satır 0: 9 9 _ 9 9 → (2,1)'deki 9 aşağı inerse 5'li = Şapka
            b[0, 0] = 9; b[1, 0] = 9; b[3, 0] = 9; b[4, 0] = 9; b[2, 1] = 9;
            Assert.IsTrue(HintFinder.TryFindBestMove(b, null, out var a, out var c));
            var pair = new HashSet<Vector2Int> { a, c };
            Assert.IsTrue(pair.SetEquals(new[] { new Vector2Int(2, 0), new Vector2Int(2, 1) }));
        }
    }
}
