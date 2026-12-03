using System.Collections.Generic;
using DunyaMutfagi.Core;
using DunyaMutfagi.Data;

namespace DunyaMutfagi.Flow
{
    /// <summary>
    /// Sahneler arası akış: ana menüde seçilen seviyeyi ve başlangıç güçlendiricilerini oyun sahnesine taşır.
    /// Game sahnesi doğrudan açılırsa (seçim yoksa) Inspector'daki seviye kullanılır.
    /// </summary>
    public static class GameFlow
    {
        public const string MainMenuScene = "MainMenu";
        public const string GameScene = "Game";

        public static LevelData SelectedLevel { get; private set; }

        static readonly List<SpecialKind> startingBoosters = new List<SpecialKind>();

        /// <summary>Seviye başında tahtaya konacak, satın alınmış güçlendiriciler.</summary>
        public static IReadOnlyList<SpecialKind> StartingBoosters => startingBoosters;

        public static void LoadGame(LevelData level, IEnumerable<SpecialKind> boosters = null)
        {
            SelectedLevel = level;
            startingBoosters.Clear();
            if (boosters != null) startingBoosters.AddRange(boosters);
            UnityEngine.Time.timeScale = 1f;
            SceneFader.LoadScene(GameScene);
        }

        /// <summary>Güçlendiriciler tahtaya konunca çağrılır (tekrar oynamada yeniden verilmez).</summary>
        public static void ConsumeStartingBoosters() => startingBoosters.Clear();

        /// <summary>
        /// Ana menü açılınca kaldığı yerden devam etsin mi (son ülkenin listesi ya da sıradaki ülkeye uçuş)?
        /// Menü bunu bir kez okur ve sıfırlar (bkz. ConsumeContinueRequest).
        /// </summary>
        static bool continueRequested;

        /// <summary>Küreyle başlayan normal ana menü.</summary>
        public static void LoadMainMenu() => LoadMenu(false);

        /// <summary>Sonuç panelindeki "Devam": menü son oynanan ülkeden devam eder.</summary>
        public static void ContinueJourney() => LoadMenu(true);

        /// <summary>Devam isteği varsa true döner ve isteği siler.</summary>
        public static bool ConsumeContinueRequest()
        {
            bool requested = continueRequested;
            continueRequested = false;
            return requested;
        }

        static void LoadMenu(bool continueJourney)
        {
            continueRequested = continueJourney;
            UnityEngine.Time.timeScale = 1f; // pause'dan çıkılmış olabilir
            SceneFader.LoadScene(MainMenuScene);
        }
    }
}
