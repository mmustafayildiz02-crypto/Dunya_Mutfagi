using DunyaMutfagi.EditorTools;
using NUnit.Framework;

namespace DunyaMutfagi.Tests
{
    public class DifficultyCurveTests
    {
        [Test]
        public void FirstLevels_MatchAgreedTable()
        {
            var t = DifficultyCurve.For(0, 0);
            Assert.AreEqual(0.90f, t.RandomWinRate, 0.001f);
            Assert.AreEqual(7, t.ExpertMovesLeft);
            Assert.AreEqual(0.70f, DifficultyCurve.For(0, 2).RandomWinRate, 0.001f);
            Assert.AreEqual(0.45f, DifficultyCurve.For(5, 2).RandomWinRate, 0.001f);
        }

        [Test]
        public void WithinCountry_GetsHarder()
        {
            for (int c = 0; c < 6; c++)
            {
                Assert.Greater(DifficultyCurve.For(c, 0).RandomWinRate, DifficultyCurve.For(c, 1).RandomWinRate);
                Assert.Greater(DifficultyCurve.For(c, 1).RandomWinRate, DifficultyCurve.For(c, 2).RandomWinRate);
                Assert.GreaterOrEqual(DifficultyCurve.For(c, 0).ExpertMovesLeft, DifficultyCurve.For(c, 2).ExpertMovesLeft);
            }
        }

        [Test]
        public void NewCountry_IsEasierThanPreviousFinale_ButTrendFalls()
        {
            for (int c = 1; c < 6; c++)
            {
                Assert.Greater(DifficultyCurve.For(c, 0).RandomWinRate, DifficultyCurve.For(c - 1, 2).RandomWinRate);
                Assert.Less(DifficultyCurve.For(c, 0).RandomWinRate, DifficultyCurve.For(c - 1, 0).RandomWinRate);
            }
        }

        [Test]
        public void ManyCountries_StayInBounds()
        {
            var t = DifficultyCurve.For(40, 5);
            Assert.GreaterOrEqual(t.RandomWinRate, 0.30f);
            Assert.GreaterOrEqual(t.ExpertMovesLeft, 1);
        }
    }
}
