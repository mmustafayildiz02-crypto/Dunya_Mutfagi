using System;
using System.Collections.Generic;
using UnityEngine;

namespace DunyaMutfagi.Data
{
    public enum Vfx
    {
        /// <summary>Tek taş patlaması (malzeme rengine boyanabilir).</summary>
        TilePop,
        /// <summary>Aşçı Bıçağı kesme izi; prefab yatay (yerel X ekseni boyunca) hazırlanır, dikeyde döndürülür.</summary>
        KnifeSlash,
        /// <summary>Düdüklü Tencere patlama dalgası / buhar.</summary>
        PotBurst,
        /// <summary>Aşçı Şapkası ışık girdabı.</summary>
        HatVortex,
        /// <summary>İki güçlendiricinin birleşmesi.</summary>
        Combo,
        /// <summary>Yeni güçlendirici oluştu (parlama).</summary>
        SpecialCreated,
        /// <summary>Seviye kazanıldı (tabak üstünde).</summary>
        WinConfetti,
        /// <summary>Küf temizlendi (beyaz-yeşil puf).</summary>
        MoldClean,
        /// <summary>Küf bir taşa yayıldı (gri-yeşil toz).</summary>
        MoldSpread,
    }

    /// <summary>
    /// Efekt prefab yuvaları (GDD 7: partikül efektleri UI/Tech Artist'te). Prefab'lar Inspector'dan
    /// değiştirilir; boş yuvalar atlanır. Resources/VfxLibrary konumunda durmalıdır.
    /// </summary>
    [CreateAssetMenu(fileName = "VfxLibrary", menuName = "Dunya Mutfagi/VFX Library")]
    public class VfxLibrary : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public Vfx id;
            public GameObject prefab;
            [Tooltip("Efekt bu süre sonra havuza geri döner (sn).")]
            [Min(0.1f)] public float lifetime = 1.5f;
            [Tooltip("Partiküllerin başlangıç rengini malzeme rengine boya (TilePop için).")]
            public bool tintWithIngredient;
            [Tooltip("Sahne açılışında önceden oluşturulacak kopya sayısı.")]
            [Min(0)] public int prewarm = 2;
        }

        public List<Entry> entries = new List<Entry>();

        public Entry Get(Vfx id) => entries.Find(e => e.id == id);
    }
}
