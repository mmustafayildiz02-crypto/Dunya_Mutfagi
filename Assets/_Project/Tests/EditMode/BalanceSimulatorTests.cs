using System.Linq;
using DunyaMutfagi.Data;
using DunyaMutfagi.EditorTools;
using NUnit.Framework;
using UnityEditor;

namespace DunyaMutfagi.Tests
{
    /// <summary>Denge simülatörü çalışıyor, tekrarlanabilir ve makul sonuç veriyor mu?</summary>
    public class BalanceSimulatorTests
    {
        static LevelData Level(string id) =>
            AssetDatabase.FindAssets("t:LevelData")
                .Select(g => AssetDatabase.LoadAssetAtPath<LevelData>(AssetDatabase.GUIDToAssetPath(g)))
                .First(l => l.id == id);

        [Test]
        public void SameSeed_GivesSameResult()
        {
            var sim = new BalanceSimulator(Level("TR_Manti"));
            var a = sim.Run(20, expert: false, seed: 7);
            var b = sim.Run(20, expert: false, seed: 7);
            Assert.AreEqual(a.Wins, b.Wins);
            Assert.AreEqual(a.AverageMovesLeft, b.AverageMovesLeft);
        }

        [Test]
        public void Bots_AreOrdered_AndMovesMatter()
        {
            var level = Level("TR_Manti");
            var random = new BalanceSimulator(level).Run(60, expert: false);
            var expert = new BalanceSimulator(level).Run(30, expert: true);
            // Zincirleme patlamalar çok taş topladığı için 3 hamlede bile ara sıra kazanılabiliyor; 1 hamle yetmemeli
            var starved = new BalanceSimulator(level, movesOverride: 1).Run(30, expert: true);

            Assert.That(expert.WinRate, Is.GreaterThanOrEqualTo(random.WinRate), "Uzman bot Rastgele bottan kötü olmamalı");
            Assert.That(random.WinRate, Is.GreaterThan(0.3f), "Mantı ilk seviye; Rastgele bot da sık kazanmalı");
            Assert.That(starved.WinRate, Is.LessThan(0.1f), "1 hamlede bütün hedefler toplanamamalı");
        }
    }
}
