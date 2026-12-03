using System;
using DunyaMutfagi.Data;
using DunyaMutfagi.Save;
using UnityEngine;

namespace DunyaMutfagi.Economy
{
    /// <summary>
    /// Oyuncunun altını, canları ve tamamladığı tarifler (GDD 6). Her değişiklik anında kaydedilir.
    /// Canlar gerçek zamanla dolar; uygulama kapalıyken geçen süre de sayılır.
    /// </summary>
    public static class PlayerProgress
    {
        static SaveData data;
        static EconomyConfig config;

        /// <summary>Altın, can ya da tarif durumu değiştiğinde.</summary>
        public static event Action Changed;

        public static EconomyConfig Config { get { EnsureLoaded(); return config; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            data = null;
            config = null;
            Changed = null;
        }

        // ---------- Test kancaları (yalnızca DunyaMutfagi.Tests erişir) ----------

        /// <summary>Saat; testlerde can dolumunu beklemeden denemek için değiştirilir.</summary>
        internal static Func<DateTime> Clock = () => DateTime.UtcNow;

        /// <summary>Verilirse Resources'taki ayar yerine bu kullanılır (testler için).</summary>
        internal static EconomyConfig ConfigOverride;

        /// <summary>Bellekteki durumu unutur; bir sonraki erişimde kayıt yeniden okunur.</summary>
        internal static void ResetForTests()
        {
            data = null;
            config = null;
            Changed = null;
        }

        static DateTime Now() => Clock();

        static void EnsureLoaded()
        {
            if (data != null) return;
            config = ConfigOverride != null ? ConfigOverride : Resources.Load<EconomyConfig>("EconomyConfig");
            if (config == null)
            {
                Debug.LogWarning("Resources/EconomyConfig bulunamadı; varsayılan değerler kullanılıyor.");
                config = ScriptableObject.CreateInstance<EconomyConfig>();
            }
            data = SaveSystem.Load() ?? new SaveData { coins = config.startingCoins, hearts = config.maxHearts };
        }

        static void Commit()
        {
            SaveSystem.Save(data);
            Changed?.Invoke();
        }

        // ---------- Altın ----------

        public static int Coins { get { EnsureLoaded(); return data.coins; } }

        public static bool CanAfford(int amount) => Coins >= amount;

        public static void AddCoins(int amount)
        {
            EnsureLoaded();
            if (amount <= 0) return;
            data.coins += amount;
            Commit();
        }

        public static bool TrySpend(int amount)
        {
            EnsureLoaded();
            if (amount < 0 || data.coins < amount) return false;
            data.coins -= amount;
            Commit();
            return true;
        }

        // ---------- Can ----------

        public static int MaxHearts => Config.maxHearts;

        public static int Hearts { get { RegenerateHearts(); return data.hearts; } }

        public static bool HeartsFull => Hearts >= MaxHearts;

        static TimeSpan RefillInterval => TimeSpan.FromMinutes(Config.heartRefillMinutes);

        /// <summary>Bir sonraki cana kalan süre; canlar doluysa null.</summary>
        public static TimeSpan? TimeToNextHeart
        {
            get
            {
                RegenerateHearts();
                if (data.hearts >= MaxHearts) return null;
                var elapsed = Now() - new DateTime(data.heartTimerStartUtcTicks, DateTimeKind.Utc);
                var left = RefillInterval - elapsed;
                return left < TimeSpan.Zero ? TimeSpan.Zero : left;
            }
        }

        static void RegenerateHearts()
        {
            EnsureLoaded();
            if (data.hearts >= MaxHearts)
            {
                if (data.heartTimerStartUtcTicks != 0) { data.heartTimerStartUtcTicks = 0; SaveSystem.Save(data); }
                return;
            }
            if (data.heartTimerStartUtcTicks == 0) { data.heartTimerStartUtcTicks = Now().Ticks; SaveSystem.Save(data); return; }

            var start = new DateTime(data.heartTimerStartUtcTicks, DateTimeKind.Utc);
            var elapsed = Now() - start;
            if (elapsed < TimeSpan.Zero) { data.heartTimerStartUtcTicks = Now().Ticks; return; } // saat geri alınmış
            int gained = (int)(elapsed.Ticks / RefillInterval.Ticks);
            if (gained <= 0) return;

            data.hearts = Mathf.Min(MaxHearts, data.hearts + gained);
            data.heartTimerStartUtcTicks = data.hearts >= MaxHearts ? 0 : start.Ticks + gained * RefillInterval.Ticks;
            Commit();
        }

        /// <summary>Seviye kaybedilince 1 can düşer.</summary>
        public static void LoseHeart()
        {
            RegenerateHearts();
            if (data.hearts <= 0) return;
            if (data.hearts >= MaxHearts) data.heartTimerStartUtcTicks = Now().Ticks;
            data.hearts--;
            Commit();
        }

        public static bool TryBuyHeartRefill()
        {
            if (HeartsFull || !TrySpend(Config.heartRefillPrice)) return false;
            data.hearts = MaxHearts;
            data.heartTimerStartUtcTicks = 0;
            Commit();
            return true;
        }

        // ---------- Tarifler ----------

        public static bool IsCompleted(LevelData level)
        {
            EnsureLoaded();
            return level != null && !string.IsNullOrEmpty(level.id) && data.completedLevels.Contains(level.id);
        }

        public static void MarkCompleted(LevelData level)
        {
            EnsureLoaded();
            if (level == null || string.IsNullOrEmpty(level.id) || data.completedLevels.Contains(level.id)) return;
            data.completedLevels.Add(level.id);
            Commit();
        }

        /// <summary>Bir ülkenin i'nci yemeği açık mı? İlk yemek hep açık; diğerleri bir öncekinin tamamlanmasıyla açılır.</summary>
        public static bool IsDishUnlocked(WorldData.Country country, int index)
        {
            if (index <= 0) return true;
            return IsCompleted(country.dishes[index - 1].level);
        }

        /// <summary>Ülkenin hazır olan (seviyesi atanmış) bütün tarifleri tamamlandı mı?</summary>
        public static bool IsCountryCompleted(WorldData.Country country) =>
            country.dishes.TrueForAll(d => d.level == null || IsCompleted(d.level));

        /// <summary>
        /// Ülkeler sırayla açılır (WorldData.CountriesInOrder): ilk ülke hep açıktır, diğerleri bir önceki ülke
        /// bitince açılır. Daha önce tarif tamamlanmış bir ülke (eski kayıtlar) kilitlenmez.
        /// </summary>
        public static bool IsCountryUnlocked(WorldData world, WorldData.Country country)
        {
            var previous = world.PreviousCountry(country);
            if (previous == null) return true;
            if (IsCountryCompleted(previous)) return true;
            return country.dishes.Exists(d => d.level != null && IsCompleted(d.level));
        }

        // ---------- Eğitim ----------

        public static bool TutorialDone
        {
            get { EnsureLoaded(); return data.tutorialDone; }
            set { EnsureLoaded(); if (data.tutorialDone == value) return; data.tutorialDone = value; Commit(); }
        }

        /// <summary>Küf engelinin tek satırlık tanıtımı görüldü mü?</summary>
        public static bool MoldTutorialDone
        {
            get { EnsureLoaded(); return data.moldTutorialDone; }
            set { EnsureLoaded(); if (data.moldTutorialDone == value) return; data.moldTutorialDone = value; Commit(); }
        }

        /// <summary>Kirli tezgâh engelinin tek satırlık tanıtımı görüldü mü?</summary>
        public static bool DirtTutorialDone
        {
            get { EnsureLoaded(); return data.dirtTutorialDone; }
            set { EnsureLoaded(); if (data.dirtTutorialDone == value) return; data.dirtTutorialDone = value; Commit(); }
        }

        /// <summary>Streç film engelinin tek satırlık tanıtımı görüldü mü?</summary>
        public static bool FilmTutorialDone
        {
            get { EnsureLoaded(); return data.filmTutorialDone; }
            set { EnsureLoaded(); if (data.filmTutorialDone == value) return; data.filmTutorialDone = value; Commit(); }
        }

        /// <summary>Buz kalıbı engelinin tek satırlık tanıtımı görüldü mü?</summary>
        public static bool IceTutorialDone
        {
            get { EnsureLoaded(); return data.iceTutorialDone; }
            set { EnsureLoaded(); if (data.iceTutorialDone == value) return; data.iceTutorialDone = value; Commit(); }
        }

        /// <summary>Taşan tencere engelinin tek satırlık tanıtımı görüldü mü?</summary>
        public static bool PotTutorialDone
        {
            get { EnsureLoaded(); return data.potTutorialDone; }
            set { EnsureLoaded(); if (data.potTutorialDone == value) return; data.potTutorialDone = value; Commit(); }
        }

        // ---------- Ayarlar ----------

        public static bool MusicOn
        {
            get { EnsureLoaded(); return data.musicOn; }
            set { EnsureLoaded(); if (data.musicOn == value) return; data.musicOn = value; Commit(); }
        }

        public static bool SfxOn
        {
            get { EnsureLoaded(); return data.sfxOn; }
            set { EnsureLoaded(); if (data.sfxOn == value) return; data.sfxOn = value; Commit(); }
        }

        public static bool VibrationOn
        {
            get { EnsureLoaded(); return data.vibrationOn; }
            set { EnsureLoaded(); if (data.vibrationOn == value) return; data.vibrationOn = value; Commit(); }
        }

        /// <summary>Kaydı sıfırlar (geliştirme/test için).</summary>
        public static void ResetAll()
        {
            SaveSystem.Delete();
            data = null;
            EnsureLoaded();
            Commit();
        }
    }
}
