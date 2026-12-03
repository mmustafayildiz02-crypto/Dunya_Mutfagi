using System;
using System.Collections.Generic;
using UnityEngine;

namespace DunyaMutfagi.Data
{
    /// <summary>
    /// Bir seviyenin (ülke + yemek) tanımı: ızgara boyutu, hamle sayısı, kullanılan malzemeler ve toplama hedefleri.
    /// </summary>
    [CreateAssetMenu(fileName = "Level_", menuName = "Dunya Mutfagi/Level")]
    public class LevelData : ScriptableObject
    {
        [Serializable]
        public class Goal
        {
            public IngredientData ingredient;
            [Min(1)] public int amount = 10;
        }

        [Header("Kimlik")]
        [Tooltip("Kayıtta kullanılan kalıcı kimlik (ör. TR_Manti). Yayından sonra değiştirilmemeli.")]
        public string id;
        public string country;
        public string dishName;

        [Tooltip("Üst ekranda şefin tabağında aşamalı dolacak yemek.")]
        public DishData dish;

        [Header("Bilgi Kartı")]
        [TextArea(3, 8)] public string history;
        public List<string> keyIngredients = new List<string>();

        [Header("Izgara")]
        [Min(3)] public int width = 8;
        [Min(3)] public int height = 8;

        [Header("Kurallar")]
        [Min(1)] public int moves = 25;

        [Tooltip("Bu seviyede tahtaya düşebilecek malzemeler.")]
        public List<IngredientData> ingredients = new List<IngredientData>();

        [Tooltip("Seviyeyi kazanmak için toplanması gereken malzemeler.")]
        public List<Goal> goals = new List<Goal>();

        [Header("Küf (engel)")]
        [Tooltip("Seviye başında küflü taş sayısı. 0 = bu seviyede küf yok.")]
        [Min(0)] public int moldStart;
        [Tooltip("Hiç küf temizlenmeyen bu kadar hamleden sonra küf bir komşu taşa yayılır.")]
        [Min(1)] public int moldSpreadEvery = 2;
        [Tooltip("Küf en fazla bu kadar taşa yayılabilir (tahta tamamen kilitlenmesin).")]
        [Min(1)] public int moldMax = 16;

        public bool HasMold => moldStart > 0;

        [Header("Kirli tezgâh (engel)")]
        [Tooltip("Seviye başında lekeli zemin hücrelerinin deseni. Lekelerin hepsi temizlenmeden seviye kazanılmaz.")]
        public Core.CellPattern dirtPattern = Core.CellPattern.None;

        public bool HasDirt => dirtPattern != Core.CellPattern.None;

        [Header("Streç film (engel)")]
        [Tooltip("Seviye başında streç filmli taşların deseni. Filmli taş kaydırılamaz; eşleşince filmi yırtılır.")]
        public Core.CellPattern filmPattern = Core.CellPattern.None;

        public bool HasFilm => filmPattern != Core.CellPattern.None;

        [Header("Buz kalıbı (engel)")]
        [Tooltip("Seviye başında buz bloklarının deseni. Buz, yanında eşleşme olunca çatlar; hepsi kırılmadan seviye kazanılmaz.")]
        public Core.CellPattern icePattern = Core.CellPattern.None;
        [Tooltip("Her buz bloğunun kat sayısı (1–2).")]
        [Range(1, 2)] public int iceLayers = 1;

        public bool HasIce => icePattern != Core.CellPattern.None;

        [Header("Taşan tencere (engel)")]
        [Tooltip("Seviye başında tencerelerin deseni (Pair = 2, Quad = 4 tencere). Yanında eşleşme olunca tencere ocaktan alınır; hepsi alınmadan seviye kazanılmaz.")]
        public Core.CellPattern potPattern = Core.CellPattern.None;
        [Tooltip("Tencerenin taşmasına kalan hamle. Taşarsa oyuncu 3 hamle kaybeder, sayaç başa döner.")]
        [Range(3, 9)] public int potTimer = 6;

        public bool HasPot => potPattern != Core.CellPattern.None;
    }
}
