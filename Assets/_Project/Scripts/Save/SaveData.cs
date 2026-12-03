using System;
using System.Collections.Generic;
using UnityEngine;

namespace DunyaMutfagi.Save
{
    /// <summary>Cihazda saklanan oyuncu ilerlemesi (JSON).</summary>
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public int coins;
        public int hearts;
        /// <summary>Bir sonraki canın dolum sayacının başladığı an (UTC tick). 0 = canlar dolu.</summary>
        public long heartTimerStartUtcTicks;
        /// <summary>Kazanılmış seviyelerin kimlikleri (LevelData.id).</summary>
        public List<string> completedLevels = new List<string>();

        /// <summary>İlk seviye eğitimi görüldü mü?</summary>
        public bool tutorialDone;

        /// <summary>Küf engelinin tanıtımı görüldü mü? (Eski kayıtlarda alan yoksa false okunur.)</summary>
        public bool moldTutorialDone;

        /// <summary>Kirli tezgâh engelinin tanıtımı görüldü mü? (Eski kayıtlarda alan yoksa false okunur.)</summary>
        public bool dirtTutorialDone;

        /// <summary>Streç film engelinin tanıtımı görüldü mü? (Eski kayıtlarda alan yoksa false okunur.)</summary>
        public bool filmTutorialDone;

        /// <summary>Buz kalıbı engelinin tanıtımı görüldü mü? (Eski kayıtlarda alan yoksa false okunur.)</summary>
        public bool iceTutorialDone;

        /// <summary>Taşan tencere engelinin tanıtımı görüldü mü? (Eski kayıtlarda alan yoksa false okunur.)</summary>
        public bool potTutorialDone;

        [Header("Ayarlar")]
        public bool musicOn = true;
        public bool sfxOn = true;
        public bool vibrationOn = true;
    }
}
