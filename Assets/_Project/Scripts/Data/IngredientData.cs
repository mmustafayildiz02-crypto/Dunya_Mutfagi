using UnityEngine;

namespace DunyaMutfagi.Data
{
    /// <summary>
    /// Izgaradaki bir malzeme taşının tanımı (GDD 8.B — ortak 3D malzeme taşları).
    /// Ülkeler arasında paylaşılır; seviyeler hangi malzemeleri kullandığını LevelData'da seçer.
    /// </summary>
    [CreateAssetMenu(fileName = "Ingredient_", menuName = "Dunya Mutfagi/Ingredient")]
    public class IngredientData : ScriptableObject
    {
        [Tooltip("Kodda ve kayıtta kullanılan benzersiz kimlik (ör. hamur, kiyma).")]
        public string id;

        [Tooltip("Oyuncuya gösterilen ad.")]
        public string displayName;

        [Tooltip("3D model gelene kadar yer tutucu taşın rengi.")]
        public Color placeholderColor = Color.white;

        [Tooltip("3D Artist'in .fbx'inden oluşturulan prefab. Boşsa yer tutucu kullanılır.")]
        public GameObject modelPrefab;

        [Tooltip("UI'daki hedef paneli için ikon (opsiyonel).")]
        public Sprite icon;
    }
}
