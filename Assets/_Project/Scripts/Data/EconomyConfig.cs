using UnityEngine;

namespace DunyaMutfagi.Data
{
    /// <summary>
    /// Ekonomi dengesi (GDD 6). Tüm değerler Game Designer tarafından Inspector'dan ayarlanır.
    /// Resources/EconomyConfig konumunda durmalıdır (PlayerProgress oradan yükler).
    /// </summary>
    [CreateAssetMenu(fileName = "EconomyConfig", menuName = "Dunya Mutfagi/Economy Config")]
    public class EconomyConfig : ScriptableObject
    {
        [Header("Başlangıç")]
        [Min(0)] public int startingCoins = 200;

        [Header("Kazanma ödülü")]
        [Min(0)] public int winBaseReward = 50;
        [Min(0)] public int rewardPerMoveLeft = 10;

        [Header("Can")]
        [Min(1)] public int maxHearts = 5;
        [Min(1)] public float heartRefillMinutes = 20f;
        [Min(0)] public int heartRefillPrice = 150;

        [Header("Seviye içi")]
        [Min(1)] public int extraMovesAmount = 5;
        [Min(0)] public int extraMovesPrice = 100;

        [Header("Başlangıç güçlendiricileri")]
        [Min(0)] public int knifeBoosterPrice = 50;
        [Min(0)] public int potBoosterPrice = 75;
        [Min(0)] public int hatBoosterPrice = 120;
    }
}
