using System.Collections.Generic;
using System.Linq;
using DunyaMutfagi.Core;
using NUnit.Framework;
using UnityEngine;
using static DunyaMutfagi.Tests.BoardTestUtil;

namespace DunyaMutfagi.Tests
{
    /// <summary>Streç film engeli: kaydırılamaz, eşleşir, yırtılınca taş kalır, taşla birlikte düşer.</summary>
    public class FilmTests
    {
        static Vector2Int V(int x, int y) => new Vector2Int(x, y);

        [Test]
        public void Apply_MarksBoard_SkipsMold_AndClearsSpecials()
        {
            var b = NoMatchBoard();
            b.SetFilm(V(0, 7), true);
            b.SetMold(V(3, 3), true);
            b.SetSpecial(V(4, 3), SpecialKind.Pot);

            Assert.AreEqual(7, FilmRules.Apply(b, CellPattern.CenterStrip), "küflü hücreye film konmaz");
            Assert.AreEqual(7, b.FilmCount);
            Assert.IsFalse(b.IsFilmed(V(0, 7)), "eski film silinir");
            Assert.IsFalse(b.IsFilmed(V(3, 3)));
            Assert.AreEqual(SpecialKind.None, b.GetSpecial(V(4, 3)), "filmli taş güçlendirici taşımaz");
        }

        [Test]
        public void FilmedTile_CannotBeSwapped_ButStillMatches()
        {
            var b = NoMatchBoard();
            b[0, 0] = 1; b[1, 0] = 1; b[2, 0] = 0; b[2, 1] = 1;
            Assert.IsTrue(b.IsValidSwap(V(2, 1), V(2, 0)));

            b.SetFilm(V(2, 1), true);
            Assert.IsFalse(b.IsValidSwap(V(2, 1), V(2, 0)), "filmli taş kaydırılamaz");
            b.SetFilm(V(2, 1), false);

            b.SetFilm(V(0, 0), true);
            b.SetFilm(V(1, 0), true);
            Assert.IsTrue(b.IsValidSwap(V(2, 1), V(2, 0)), "filmli taşlar eşleşmeye katılır");
        }

        [Test]
        public void ExtractAndTear_KeepsTile_AndRemovesItFromPoppedCells()
        {
            var b = NoMatchBoard();
            b.SetFilm(V(1, 0), true);
            int type = b[1, 0];
            var cells = new HashSet<Vector2Int> { V(0, 0), V(1, 0), V(2, 0) };

            var torn = FilmRules.ExtractAndTear(b, cells);
            CollectionAssert.AreEquivalent(new[] { V(1, 0) }, torn);
            CollectionAssert.AreEquivalent(new[] { V(0, 0), V(2, 0) }, cells, "filmli taş patlamaz");
            Assert.IsFalse(b.IsFilmed(V(1, 0)));
            Assert.AreEqual(type, b[1, 0], "taş yerinde kalır");

            Assert.IsEmpty(FilmRules.ExtractAndTear(b, new HashSet<Vector2Int> { V(1, 0) }), "tek kat");
        }

        [Test]
        public void PowerUpArea_TearsFilm()
        {
            var b = NoMatchBoard();
            FilmRules.Apply(b, CellPattern.BottomStrip);
            b.SetSpecial(V(1, 1), SpecialKind.KnifeHorizontal);
            b.SetFilm(V(1, 1), false);
            var cells = new HashSet<Vector2Int> { V(1, 1) };
            SpecialResolver.Expand(b, cells, new HashSet<Vector2Int>(), new HashSet<Vector2Int>());

            Assert.AreEqual(7, FilmRules.ExtractAndTear(b, cells).Count, "bıçak satırdaki diğer 7 filmi yırtar");
            Assert.AreEqual(8, b.FilmCount, "alt satır kalır");
            Assert.AreEqual(1, cells.Count, "yalnızca bıçaklı taş patlar");
        }

        [Test]
        public void TearAt_TearsFilmOnSpawnCell()
        {
            var b = NoMatchBoard();
            b.SetFilm(V(2, 2), true);
            Assert.IsTrue(FilmRules.TearAt(b, V(2, 2)));
            Assert.IsFalse(b.IsFilmed(V(2, 2)));
            Assert.IsFalse(FilmRules.TearAt(b, V(2, 2)));
        }

        [Test]
        public void Film_MovesWithTile_OnCollapse_AndStaysOnShuffle()
        {
            var b = NoMatchBoard();
            b.SetFilm(V(4, 3), true);
            int type = b[4, 3];

            b.ClearCell(V(4, 0));
            b.Collapse();
            Assert.IsTrue(b.IsFilmed(V(4, 2)) && !b.IsFilmed(V(4, 3)), "film taşla birlikte düşer");
            Assert.AreEqual(type, b[4, 2]);

            b.Refill(4, new System.Random(1));
            Assert.AreEqual(1, b.FilmCount, "yeni taşlar filmsiz gelir");

            b.FillWithoutMatches(4, new System.Random(2));
            Assert.IsTrue(b.IsFilmed(V(4, 2)), "karıştırma filmi yerinde bırakır");

            b.ClearCell(V(4, 2));
            Assert.IsFalse(b.IsFilmed(V(4, 2)));
            b.SetFilm(V(1, 1), true);
            b.Clear();
            Assert.AreEqual(0, b.FilmCount);
        }

        [Test]
        public void FreeCells_ExcludeFilm()
        {
            var b = NoMatchBoard();
            b.SetFilm(V(0, 0), true);
            b.SetMold(V(1, 0), true);
            Assert.IsFalse(FilmRules.IsFree(b, V(0, 0)));
            Assert.IsFalse(FilmRules.IsFree(b, V(1, 0)));
            Assert.IsTrue(FilmRules.IsFree(b, V(2, 0)));
        }

        [Test]
        public void HintFinder_PrefersMoveThatTearsFilm()
        {
            var b = NoMatchBoard();
            // A: alt satırda (2,1)→(2,0) 1-1-1 yapar
            b[0, 0] = 1; b[1, 0] = 1; b[2, 1] = 1;
            // B: üst satırda (2,6)→(2,7) 1-1-1 yapar
            b[0, 7] = 1; b[1, 7] = 1; b[2, 6] = 1; b[3, 7] = 3;

            Assert.IsTrue(HintFinder.TryFindBestMove(b, null, out var a0, out var b0));
            Assert.IsFalse(IsPair(a0, b0, V(2, 6), V(2, 7)), "filmsiz tahtada B öne çıkmamalı (deneme anlamlı olsun)");

            b.SetFilm(V(0, 7), true); b.SetFilm(V(1, 7), true);
            Assert.IsTrue(HintFinder.TryFindBestMove(b, null, out var a1, out var b1));
            Assert.IsTrue(IsPair(a1, b1, V(2, 6), V(2, 7)), "filmi yırtan hamle seçilmeli");
        }

        static bool IsPair(Vector2Int a, Vector2Int b, Vector2Int x, Vector2Int y) => (a == x && b == y) || (a == y && b == x);

        [Test]
        public void Simulator_FilmMakesLevelHarder()
        {
            var level = UnityEditor.AssetDatabase.FindAssets("t:LevelData")
                .Select(g => UnityEditor.AssetDatabase.LoadAssetAtPath<Data.LevelData>(UnityEditor.AssetDatabase.GUIDToAssetPath(g)))
                .First(l => l.id == "TR_Manti");
            var filmed = Object.Instantiate(level);
            try
            {
                filmed.filmPattern = CellPattern.CenterBlock;
                var plain = new EditorTools.BalanceSimulator(level).Run(40, expert: true, seed: 3);
                var withFilm = new EditorTools.BalanceSimulator(filmed).Run(40, expert: true, seed: 3);
                Assert.That(withFilm.AverageMovesLeft, Is.LessThan(plain.AverageMovesLeft), "film fazladan hamle istemeli");
            }
            finally
            {
                Object.DestroyImmediate(filmed);
            }
        }
    }
}
