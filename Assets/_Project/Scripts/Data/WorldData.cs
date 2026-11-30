using System;
using System.Collections.Generic;
using UnityEngine;

namespace DunyaMutfagi.Data
{
    /// <summary>
    /// Ana menü dünyası: kıtalar → ülkeler → yemekler (GDD 3).
    /// Konumlar enlem/boylam (derece) olarak tutulur; küre bunlardan yerleşim yapar.
    /// </summary>
    [CreateAssetMenu(fileName = "World", menuName = "Dunya Mutfagi/World")]
    public class WorldData : ScriptableObject
    {
        [Serializable]
        public class Dish
        {
            public string name;
            [Tooltip("Boşsa yemek kilitli / 'Yakında' gösterilir.")]
            public LevelData level;
        }

        [Serializable]
        public class Country
        {
            public string name;
            public Color flagColor = Color.red;
            [Tooltip("x = enlem, y = boylam (derece).")]
            public Vector2 latLon;
            public List<Dish> dishes = new List<Dish>();
        }

        [Serializable]
        public class Continent
        {
            public string name;
            [Tooltip("Kıtanın küredeki merkezi: x = enlem, y = boylam (derece).")]
            public Vector2 latLon;
            public List<Country> countries = new List<Country>();
        }

        public List<Continent> continents = new List<Continent>();

        /// <summary>Enlem/boylamı küre yerel uzayında birim yöne çevirir (boylam 0 kameraya, -Z'ye bakar).</summary>
        public static Vector3 LatLonToDirection(Vector2 latLon)
        {
            float lat = latLon.x * Mathf.Deg2Rad;
            float lon = latLon.y * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(lat) * Mathf.Sin(lon), Mathf.Sin(lat), -Mathf.Cos(lat) * Mathf.Cos(lon));
        }
    }
}
