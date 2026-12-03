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
    }
}
