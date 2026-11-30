using DunyaMutfagi.Core;
using NUnit.Framework;
using UnityEngine;
using static DunyaMutfagi.Tests.BoardTestUtil;

namespace DunyaMutfagi.Tests
{
    public class BoardTests
    {
        [Test]
        public void FillWithoutMatches_NeverStartsWithAMatch([Values(1, 2, 3, 42, 1234)] int seed)
        {
            var b = new Board(8, 8);
            b.FillWithoutMatches(4, new System.Random(seed));
            Assert.IsEmpty(MatchFinder.FindAll(b));
            foreach (var p in b.AllCells()) Assert.That(b[p], Is.InRange(0, 3));
        }

        [Test]
        public void Collapse_MovesTilesAndSpecialsDown()
        {
            var b = NoMatchBoard();
            int typeAbove = b[2, 5];
            b.SetSpecial(new Vector2Int(2, 5), SpecialKind.Pot);
            b.ClearCell(new Vector2Int(2, 1));

            var moves = b.Collapse();

            Assert.AreEqual(typeAbove, b[2, 4]);
            Assert.AreEqual(SpecialKind.Pot, b.GetSpecial(new Vector2Int(2, 4)));
            Assert.AreEqual(Board.Empty, b[2, 7]);
            Assert.AreEqual(6, moves.Count); // y=2..7 bir aşağı iner
        }

        [Test]
        public void Refill_FillsEveryEmptyCell()
        {
            var b = NoMatchBoard();
            b.ClearCell(new Vector2Int(0, 7));
            b.ClearCell(new Vector2Int(5, 6));
            var filled = b.Refill(4, new System.Random(7));
            Assert.AreEqual(2, filled.Count);
            foreach (var p in b.AllCells()) Assert.AreNotEqual(Board.Empty, b[p]);
        }

        [Test]
        public void IsValidSwap_OnlyMatchCreatingSwapsAreValid()
        {
            var b = NoMatchBoard();
            b[0, 0] = 1; b[1, 0] = 1; b[2, 0] = 0; b[2, 1] = 1;
            Assert.IsTrue(b.IsValidSwap(new Vector2Int(2, 0), new Vector2Int(2, 1)), "1,1,_ + yukarıdan 1 → eşleşme");
            Assert.IsFalse(b.IsValidSwap(new Vector2Int(3, 6), new Vector2Int(3, 7)), "eşleşme yok");
            Assert.IsFalse(b.IsValidSwap(new Vector2Int(7, 7), new Vector2Int(8, 7)), "tahta dışı");
        }

        [Test]
        public void IsValidSwap_HatAndSpecialPairsAreAlwaysValid()
        {
            var b = NoMatchBoard();
            PutHat(b, new Vector2Int(0, 0));
            Assert.IsTrue(b.IsValidSwap(new Vector2Int(0, 0), new Vector2Int(1, 0)));

            b.SetSpecial(new Vector2Int(4, 4), SpecialKind.Pot);
            b.SetSpecial(new Vector2Int(5, 4), SpecialKind.KnifeVertical);
            Assert.IsTrue(b.IsValidSwap(new Vector2Int(4, 4), new Vector2Int(5, 4)));
        }

        [Test]
        public void Swap_SwapsTypesAndSpecials()
        {
            var b = NoMatchBoard();
            var p = new Vector2Int(1, 1); var q = new Vector2Int(2, 1);
            int tp = b[p], tq = b[q];
            b.SetSpecial(p, SpecialKind.KnifeHorizontal);
            b.Swap(p, q);
            Assert.AreEqual(tq, b[p]);
            Assert.AreEqual(tp, b[q]);
            Assert.AreEqual(SpecialKind.KnifeHorizontal, b.GetSpecial(q));
            Assert.AreEqual(SpecialKind.None, b.GetSpecial(p));
        }
    }
}
