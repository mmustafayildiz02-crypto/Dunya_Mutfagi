using UnityEngine;

namespace DunyaMutfagi.EditorTools
{
    /// <summary>
    /// Testere dişi zorluk eğrisi: her seviyenin denge hedefi, ülkenin açılış sırasından ve yemeğin ülke içindeki
    /// sırasından hesaplanır. Ülkenin 3. yemeği belirgin zor, sıradaki ülkenin 1. yemeği yine biraz kolay; genel
    /// eğilim aşağı iner. Zorluk hamle sayısıyla ayarlanır (malzeme hedefleri sabit kalır).
    /// Yeni ülke eklenince formül kendiliğinden devam eder.
    /// </summary>
    public static class DifficultyCurve
    {
        public struct Target
        {
            /// <summary>Rastgele botun hedef kazanma oranı (0–1).</summary>
            public float RandomWinRate;
            /// <summary>Uzman botun kazandığında kalması hedeflenen ortalama hamle.</summary>
            public int ExpertMovesLeft;
        }

        /// <summary>Uzman bot her seviyede en az bu oranla kazanmalı.</summary>
        public const float ExpertMinWinRate = 0.95f;

        /// <summary>Rastgele bot oranının hedeften bu kadar puan sapması kabul edilir.</summary>
        public const float RandomTolerance = 0.05f;

        const float FirstDishStart = 0.90f;   // ilk ülkenin 1. yemeği
        const float PerCountryDrop = 0.05f;   // her ülkede 1. yemek bu kadar zorlaşır
        const float MinRandomWinRate = 0.30f;
        static readonly float[] DishOffset = { 0f, 0.08f, 0.20f }; // ülke içinde 1., 2., 3. yemek

        /// <param name="countryIndex">Ülkenin açılış sırası (0 = Türkiye).</param>
        /// <param name="dishIndex">Yemeğin ülke içindeki sırası (0 = ilk). 3. ve sonrası "zor yemek" sayılır.</param>
        public static Target For(int countryIndex, int dishIndex)
        {
            int c = Mathf.Max(0, countryIndex);
            int d = Mathf.Clamp(dishIndex, 0, DishOffset.Length - 1);

            float first = FirstDishStart - PerCountryDrop * c;
            float random = Mathf.Max(MinRandomWinRate, first - DishOffset[d]);

            int expertFirst = Mathf.Max(3, Mathf.FloorToInt(7f - 0.5f * c));
            int expert = Mathf.Max(1, expertFirst - 2 * d);

            return new Target { RandomWinRate = random, ExpertMovesLeft = expert };
        }
    }
}
