using UnityEngine;

namespace DunyaMutfagi.Gameplay
{
    /// <summary>
    /// Oyunu durdurur (Time.timeScale = 0) ve tahta girdisini kapatır. Birden fazla panel
    /// (Pause, Ayarlar) aynı anda isteyebilir; son panel kapanınca oyun devam eder.
    /// </summary>
    public class GamePause : MonoBehaviour
    {
        [SerializeField] LevelSession session;

        int requests;
        bool savedInput;

        public bool IsPaused => requests > 0;

        public void Pause()
        {
            if (requests++ > 0) return;
            savedInput = session.Board.InputEnabled;
            session.Board.InputEnabled = false;
            Time.timeScale = 0f;
        }

        public void Resume()
        {
            if (requests == 0 || --requests > 0) return;
            Time.timeScale = 1f;
            session.Board.InputEnabled = savedInput && session.State == LevelState.Playing;
        }

        void OnDestroy() => Time.timeScale = 1f;
    }
}
