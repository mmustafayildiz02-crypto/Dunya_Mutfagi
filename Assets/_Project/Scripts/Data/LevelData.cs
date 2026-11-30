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
        public string country;
        public string dishName;

        [Header("Izgara")]
        [Min(3)] public int width = 8;
        [Min(3)] public int height = 8;

        [Header("Kurallar")]
        [Min(1)] public int moves = 25;

        [Tooltip("Bu seviyede tahtaya düşebilecek malzemeler.")]
        public List<IngredientData> ingredients = new List<IngredientData>();

        [Tooltip("Seviyeyi kazanmak için toplanması gereken malzemeler.")]
        public List<Goal> goals = new List<Goal>();
    }
}
