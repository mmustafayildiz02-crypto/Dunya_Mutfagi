using System.Collections.Generic;
using System.Linq;
using DunyaMutfagi.Core;
using NUnit.Framework;
using UnityEngine;
using static DunyaMutfagi.Tests.BoardTestUtil;

namespace DunyaMutfagi.Tests
{
    /// <summary>Buz kalıbı engeli: taş yerine durur, kaydırılamaz, eşleşmez, düşer; yanında eşleşmeyle kat kat kırılır.</summary>
    public class IceTests
    {
        static Vector2Int V(int x, int y) => new Vector2Int(x, y);

        [Test]
        public void Apply_PlacesIceWithLayers_AndReplacesOldIce()
        {
            var b = NoMatchBoard();
            b.SetIce(V(0, 7), 1);
            b.SetSpecial(V(3, 3), SpecialKind.Pot);
            b.SetMold(V(4, 3), true);

            Assert.AreEqual(8, IceRules.Apply(b, CellPattern.CenterStrip, 2));
            Assert.AreEqual(8, b.IceCount);
            Assert.IsFalse(b.IsIce(V(0, 7)), "eski buz silinir");
            Assert.AreEqual(Board.Empty, b[V(0, 7)], "silinen buzun yeri boş kalır (sonra doldurulur)");
            Assert.AreEqual(2, b.IceLayers(V(3, 3)));
            Assert.AreEqual(SpecialKind.None, b.GetSpecial(V(3, 3)), "buz güçlendirici taşımaz");
            Assert.IsFalse(b.IsMoldy(V(4, 3)), "buz küfü siler");

            Assert.AreEqual(0, IceRules.Apply(b, CellPattern.None, 1));
            Assert.AreEqual(0, b.IceCount);
        }

        [Test]
        public void Ice_CannotBeSwapped_AndDoesNotMatch()
        {
            var b = NoMatchBoard();
            // (2,1)→(2,0) normalde 1-1-1 yapar
            b[0, 0] = 1; b[1, 0] = 1; b[2, 1] = 1;
            Assert.IsTrue(b.IsValidSwap(V(2, 1), V(2, 0)));

            b.SetIce(V(1, 0), 1);
            Assert.IsFalse(b.IsValidSwap(V(2, 1), V(2, 0)), "buz eşleşmeye katılmaz");
            Assert.IsFalse(b.IsValidSwap(V(1, 0), V(1, 1)), "buz kaydırılamaz");
            Assert.IsEmpty(MatchFinder.FindAll(b));
        }

        [Test]
        public void ExtractAndCrack_CracksOneLayerPerClear_ThenBreaks()
        {
            var b = NoMatchBoard();
            b.SetIce(V(1, 1), 2);
            // Buzun iki komşusu birden patlıyor: yine yalnız bir kat çatlar
            var cells = new HashSet<Vector2Int> { V(0, 1), V(1, 0), V(5, 5) };
            var cracked = IceRules.ExtractAndCrack(b, cells);
            CollectionAssert.AreEquivalent(new[] { (V(1, 1), 1) }, cracked);
            Assert.AreEqual(1, b.IceLayers(V(1, 1)));

            cracked = IceRules.ExtractAndCrack(b, new HashSet<Vector2Int> { V(2, 1) });
            CollectionAssert.AreEquivalent(new[] { (V(1, 1), 0) }, cracked);
            Assert.IsFalse(b.IsIce(V(1, 1)));
            Assert.AreEqual(Board.Empty, b[V(1, 1)], "kırılan buzun yeri boşalır");

            Assert.IsEmpty(IceRules.ExtractAndCrack(b, new HashSet<Vector2Int> { V(6, 6) }), "uzak patlama buza dokunmaz");
        }

        [Test]
        public void PowerUpArea_CracksIce_AndIceIsNotPopped()
        {
            var b = NoMatchBoard();
            IceRules.Apply(b, CellPattern.BottomStrip, 2);
            // Dikey bıçak (1,2)'de: sütunun alttaki iki buzu etki alanında
            b.SetSpecial(V(1, 2), SpecialKind.KnifeVertical);
            var cells = new HashSet<Vector2Int> { V(1, 2) };
            SpecialResolver.Expand(b, cells, new HashSet<Vector2Int>(), new HashSet<Vector2Int>());
            var cracked = IceRules.ExtractAndCrack(b, cells);
            CollectionAssert.AreEquivalent(new[] { (V(1, 0), 1), (V(1, 1), 1) }, cracked, "bıçağın değdiği buzlar bir kat çatlar");
            Assert.AreEqual(6, cells.Count, "buz patlatılacak hücrelerden çıkar");
            Assert.AreEqual(16, b.IceCount, "hiçbiri kırılmadı (2 kat)");
        }

        [Test]
        public void Ice_FallsWithLayers_StaysOnShuffle_AndIsNotRefilled()
        {
            var b = NoMatchBoard();
            b.SetIce(V(4, 3), 2);
            b.ClearCell(V(4, 2));
            b.Collapse();
            Assert.IsTrue(b.IsIce(V(4, 2)) && !b.IsIce(V(4, 3)), "buz düşer");
            Assert.AreEqual(2, b.IceLayers(V(4, 2)), "katı da düşer");

            b.Refill(4, new System.Random(1));
            Assert.AreEqual(1, b.IceCount, "yeni taşlar buz olmaz");

            b.FillWithoutMatches(4, new System.Random(2));
            Assert.AreEqual(2, b.IceLayers(V(4, 2)), "karıştırma buzu yerinde bırakır");
            Assert.IsEmpty(MatchFinder.FindAll(b));
        }

        [Test]
        public void FreeCells_AndFilm_SkipIce()
        {
            var b = NoMatchBoard();
            IceRules.Apply(b, CellPattern.CenterStrip, 1);
            Assert.IsFalse(FilmRules.IsFree(b, V(3, 3)));
            Assert.AreEqual(0, FilmRules.Apply(b, CellPattern.CenterStrip), "buza film konmaz");
        }

        [Test]
        public void HintFinder_PrefersMoveThatCracksIce()
        {
            var b = NoMatchBoard();
            // A: alt satırda (2,1)→(2,0) 1-1-1 yapar
            b[0, 0] = 1; b[1, 0] = 1; b[2, 1] = 1;
            // B: üst satırda (2,6)→(2,7) 1-1-1 yapar
            b[0, 7] = 1; b[1, 7] = 1; b[2, 6] = 1; b[3, 7] = 3;

            Assert.IsTrue(HintFinder.TryFindBestMove(b, null, out var a0, out var b0));
            Assert.IsFalse(IsPair(a0, b0, V(2, 6), V(2, 7)), "buzsuz tahtada B öne çıkmamalı (deneme anlamlı olsun)");

            b.SetIce(V(0, 6), 1); b.SetIce(V(1, 6), 1);
            Assert.IsTrue(HintFinder.TryFindBestMove(b, null, out var a1, out var b1));
            Assert.IsTrue(IsPair(a1, b1, V(2, 6), V(2, 7)), "buzu çatlatan hamle seçilmeli");
        }

        static bool IsPair(Vector2Int a, Vector2Int b, Vector2Int x, Vector2Int y) => (a == x && b == y) || (a == y && b == x);

        [Test]
        public void Simulator_RequiresBreakingAllIce()
        {
            var level = UnityEditor.AssetDatabase.FindAssets("t:LevelData")
                .Select(g => UnityEditor.AssetDatabase.LoadAssetAtPath<Data.LevelData>(UnityEditor.AssetDatabase.GUIDToAssetPath(g)))
                .First(l => l.id == "TR_Manti");
            var iced = Object.Instantiate(level);
            try
            {
                iced.icePattern = CellPattern.CenterStrip;
                iced.iceLayers = 2;
                var plain = new EditorTools.BalanceSimulator(level).Run(40, expert: true, seed: 3);
                var withIce = new EditorTools.BalanceSimulator(iced).Run(40, expert: true, seed: 3);
                Assert.That(withIce.AverageMovesLeft, Is.LessThan(plain.AverageMovesLeft), "buz fazladan hamle istemeli");
                Assert.That(withIce.WinRate, Is.LessThanOrEqualTo(plain.WinRate));
            }
            finally
            {
                Object.DestroyImmediate(iced);
            }
        }
    }
}
