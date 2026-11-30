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

        static void EnsureLoaded()
        {
            if (data != null) return;
            config = Resources.Load<EconomyConfig>("EconomyConfig");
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
                var elapsed = DateTime.UtcNow - new DateTime(data.heartTimerStartUtcTicks, DateTimeKind.Utc);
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
            if (data.heartTimerStartUtcTicks == 0) { data.heartTimerStartUtcTicks = DateTime.UtcNow.Ticks; SaveSystem.Save(data); return; }

            var start = new DateTime(data.heartTimerStartUtcTicks, DateTimeKind.Utc);
            var elapsed = DateTime.UtcNow - start;
            if (elapsed < TimeSpan.Zero) { data.heartTimerStartUtcTicks = DateTime.UtcNow.Ticks; return; } // saat geri alınmış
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
            if (data.hearts >= MaxHearts) data.heartTimerStartUtcTicks = DateTime.UtcNow.Ticks;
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
