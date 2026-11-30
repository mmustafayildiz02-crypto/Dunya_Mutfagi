using DunyaMutfagi.Data;
using UnityEngine.SceneManagement;

namespace DunyaMutfagi.Flow
{
    /// <summary>
    /// Sahneler arası akış: ana menüde seçilen seviyeyi oyun sahnesine taşır.
    /// Game sahnesi doğrudan açılırsa (seçim yoksa) Inspector'daki seviye kullanılır.
    /// </summary>
    public static class GameFlow
    {
        public const string MainMenuScene = "MainMenu";
        public const string GameScene = "Game";

        public static LevelData SelectedLevel { get; private set; }

        public static void LoadGame(LevelData level)
        {
            SelectedLevel = level;
            SceneManager.LoadScene(GameScene);
        }

        public static void LoadMainMenu()
        {
            SceneManager.LoadScene(MainMenuScene);
        }
    }
}
