using System;
using System.Collections.Generic;
using System.IO;
using DunyaMutfagi.Data;
using DunyaMutfagi.Economy;
using DunyaMutfagi.Save;
using NUnit.Framework;
using UnityEngine;

namespace DunyaMutfagi.Tests
{
    /// <summary>Altın, can ve tarif kayıtları. Gerçek kayda dokunmaz: geçici klasör ve sahte saat kullanır.</summary>
    public class PlayerProgressTests
    {
        string tempDir;
        DateTime now;
        EconomyConfig config;

        [SetUp]
        public void SetUp()
        {
            tempDir = Path.Combine(Path.GetTempPath(), "DunyaMutfagiTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            SaveSystem.DirectoryOverride = tempDir;

            config = ScriptableObject.CreateInstance<EconomyConfig>();
            config.startingCoins = 200;
            config.maxHearts = 5;
            config.heartRefillMinutes = 20;
            config.heartRefillPrice = 150;
            PlayerProgress.ConfigOverride = config;

            now = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
            PlayerProgress.Clock = () => now;
            PlayerProgress.ResetForTests();
        }

        [TearDown]
        public void TearDown()
        {
            PlayerProgress.ResetForTests();
            PlayerProgress.Clock = () => DateTime.UtcNow;
            PlayerProgress.ConfigOverride = null;
            SaveSystem.DirectoryOverride = null;
            UnityEngine.Object.DestroyImmediate(config);
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
        }

        static void Reload() => PlayerProgress.ResetForTests();

        [Test]
        public void NewSave_StartsWithConfigValues()
        {
            Assert.AreEqual(200, PlayerProgress.Coins);
            Assert.AreEqual(5, PlayerProgress.Hearts);
            Assert.IsNull(PlayerProgress.TimeToNextHeart);
        }

        [Test]
        public void TrySpend_FailsWhenTooPoor_AndPersistsWhenItSucceeds()
        {
            Assert.IsFalse(PlayerProgress.TrySpend(500));
            Assert.AreEqual(200, PlayerProgress.Coins);

            Assert.IsTrue(PlayerProgress.TrySpend(120));
            Reload();
            Assert.AreEqual(80, PlayerProgress.Coins, "kayıttan geri okunmalı");
        }

        [Test]
        public void Hearts_RefillOverTime()
        {
            PlayerProgress.LoseHeart();
            PlayerProgress.LoseHeart();
            Assert.AreEqual(3, PlayerProgress.Hearts);
            Assert.AreEqual(TimeSpan.FromMinutes(20), PlayerProgress.TimeToNextHeart);

            now = now.AddMinutes(19);
            Assert.AreEqual(3, PlayerProgress.Hearts);

            now = now.AddMinutes(1);
            Assert.AreEqual(4, PlayerProgress.Hearts, "20 dk sonra +1");
            Assert.AreEqual(TimeSpan.FromMinutes(20), PlayerProgress.TimeToNextHeart, "sayaç yeniden başlar");

            now = now.AddHours(5);
            Assert.AreEqual(5, PlayerProgress.Hearts, "en fazla 5");
            Assert.IsNull(PlayerProgress.TimeToNextHeart);
        }

        [Test]
        public void Hearts_RefillWhileAppIsClosed()
        {
            PlayerProgress.LoseHeart();
            PlayerProgress.LoseHeart();
            Reload();
            now = now.AddMinutes(45);
            Assert.AreEqual(5, PlayerProgress.Hearts);
        }

        [Test]
        public void HeartRefill_CostsCoins_AndOnlyWhenNotFull()
        {
            Assert.IsFalse(PlayerProgress.TryBuyHeartRefill(), "canlar doluyken satın alınmaz");
            PlayerProgress.LoseHeart();
            Assert.IsTrue(PlayerProgress.TryBuyHeartRefill());
            Assert.AreEqual(5, PlayerProgress.Hearts);
            Assert.AreEqual(50, PlayerProgress.Coins);
            Assert.IsFalse(PlayerProgress.TryBuyHeartRefill());
        }

        [Test]
        public void DishUnlockChain_FollowsCompletion()
        {
            var l1 = ScriptableObject.CreateInstance<LevelData>(); l1.id = "T1";
            var l2 = ScriptableObject.CreateInstance<LevelData>(); l2.id = "T2";
            var country = new WorldData.Country
            {
                dishes = new List<WorldData.Dish> { new WorldData.Dish { level = l1 }, new WorldData.Dish { level = l2 }, new WorldData.Dish() }
            };
            try
            {
                Assert.IsTrue(PlayerProgress.IsDishUnlocked(country, 0));
                Assert.IsFalse(PlayerProgress.IsDishUnlocked(country, 1));

                PlayerProgress.MarkCompleted(l1);
                Reload();
                Assert.IsTrue(PlayerProgress.IsCompleted(l1));
                Assert.IsTrue(PlayerProgress.IsDishUnlocked(country, 1));
                Assert.IsFalse(PlayerProgress.IsDishUnlocked(country, 2));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(l1);
                UnityEngine.Object.DestroyImmediate(l2);
            }
        }

        [Test]
        public void Settings_ArePersisted()
        {
            Assert.IsTrue(PlayerProgress.MusicOn);
            PlayerProgress.MusicOn = false;
            PlayerProgress.TutorialDone = true;
            Reload();
            Assert.IsFalse(PlayerProgress.MusicOn);
            Assert.IsTrue(PlayerProgress.TutorialDone);
            Assert.IsTrue(PlayerProgress.SfxOn);
        }
    }
}
