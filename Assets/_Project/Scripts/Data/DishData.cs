using System;
using System.Collections.Generic;
using UnityEngine;

namespace DunyaMutfagi.Data
{
    /// <summary>
    /// Üst ekranda aşamalı dolan bitmiş yemek (GDD 4 ve 8.D): her katman ayrı bir prefab
    /// ve bir hedef malzemeye bağlı olarak tabakta belirir.
    /// </summary>
    [CreateAssetMenu(fileName = "Dish_", menuName = "Dunya Mutfagi/Dish")]
    public class DishData : ScriptableObject
    {
        public enum LayerMode
        {
            /// <summary>Prefab'ın çocukları ilerlemeyle birer birer belirir (ör. mantı taneleri).</summary>
            CountUp,
            /// <summary>Katman ilerlemeyle 0'dan tam boyuta büyür (ör. yoğurt).</summary>
            Grow,
            /// <summary>Seviye kazanılınca yerleşir (ör. salça ve nane).</summary>
            OnWin,
        }

        [Serializable]
        public class Layer
        {
            public string name;
            public GameObject prefab;
            public LayerMode mode;
            [Tooltip("Bu katmanı dolduran hedef malzeme (OnWin için boş bırakılır).")]
            public IngredientData drivenBy;
        }

        public string dishName;

        [Tooltip("Katmanlar tabakta alttan üste bu sırayla dizilir.")]
        public List<Layer> layers = new List<Layer>();
    }
}
