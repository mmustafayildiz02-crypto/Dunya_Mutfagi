using System;
using UnityEngine;

namespace DunyaMutfagi.Data
{
    /// <summary>
    /// Güçlendirici (Aşçı Bıçağı, Düdüklü Tencere, Aşçı Şapkası) 3D model yuvaları (GDD 5 ve 8.C).
    /// Yuva boşsa taş, koddaki yer tutucu şekille çizilir. Resources/PowerUpLibrary konumunda durmalıdır.
    /// </summary>
    [CreateAssetMenu(fileName = "PowerUpLibrary", menuName = "Dunya Mutfagi/Power-Up Library")]
    public class PowerUpLibrary : ScriptableObject
    {
        /// <summary>Bu ada sahip çocuk objenin altındaki renderer'lar malzeme rengine boyanır.</summary>
        public const string TintChildName = "Tint";

        [Serializable]
        public class Slot
        {
            [Tooltip("3D Artist'in .fbx'inden oluşturulan prefab. Boşsa yer tutucu şekil kullanılır. " +
                     "Kurallar: 1×1×1 kutuya sığar, pivot geometrik merkezde, ön yüz −Z'ye bakar. " +
                     "Malzeme rengini alması gereken parçalar 'Tint' adlı bir çocuğun altına konur.")]
            public GameObject prefab;

            [Tooltip("Modelin arkasında malzeme renginde bir taban gösterilsin mi? " +
                     "Model malzemeyi 'Tint' ile gösteriyorsa kapatılabilir.")]
            public bool ingredientBase = true;
        }

        [Tooltip("Aşçı Bıçağı. YATAY modellenir (yerel X ekseni boyunca); dikey bıçakta kod 90° döndürür.")]
        public Slot knife = new Slot();

        [Tooltip("Düdüklü Tencere.")]
        public Slot pot = new Slot();

        [Tooltip("Aşçı Şapkası. Rengi yoktur; ingredientBase ve Tint yok sayılır.")]
        public Slot hat = new Slot { ingredientBase = false };

        [Tooltip("Kodla çizilen yer tutucu şekillerin (boş yuvalar, model yokken malzeme küpü, malzeme tabanı) " +
                 "materyali. Renk _BaseColor ile parça başına verilir. Boşsa Unity'nin varsayılan materyali kullanılır.")]
        public Material placeholderMaterial;

        static PowerUpLibrary cached;
        static bool loaded;

        /// <summary>Resources'tan yüklenen kütüphane (yoksa null; taşlar yer tutucuya düşer).</summary>
        public static PowerUpLibrary Instance
        {
            get
            {
                if (!loaded)
                {
                    cached = Resources.Load<PowerUpLibrary>("PowerUpLibrary");
                    loaded = true;
                }
                return Override != null ? Override : cached;
            }
        }

        /// <summary>Testler için: gerçek asset yerine kullanılacak kütüphane.</summary>
        internal static PowerUpLibrary Override;
    }
}
