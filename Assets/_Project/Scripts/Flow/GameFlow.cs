using System.Collections.Generic;
using DunyaMutfagi.Core;
using DunyaMutfagi.Data;
using UnityEngine.SceneManagement;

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
            SceneManager.LoadScene(GameScene);
        }

        /// <summary>Güçlendiriciler tahtaya konunca çağrılır (tekrar oynamada yeniden verilmez).</summary>
        public static void ConsumeStartingBoosters() => startingBoosters.Clear();

        public static void LoadMainMenu()
        {
            UnityEngine.Time.timeScale = 1f; // pause'dan çıkılmış olabilir
            SceneManager.LoadScene(MainMenuScene);
        }
    }
}
