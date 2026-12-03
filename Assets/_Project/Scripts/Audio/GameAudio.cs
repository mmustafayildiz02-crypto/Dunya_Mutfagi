using DunyaMutfagi.Core;
using DunyaMutfagi.Data;
using DunyaMutfagi.Gameplay;
using DunyaMutfagi.Kitchen;
using UnityEngine;

namespace DunyaMutfagi.Audio
{
    /// <summary>Oyun sahnesindeki olayları seslere (ve titreşime) bağlayan köprü.</summary>
    public class GameAudio : MonoBehaviour
    {
        [SerializeField] LevelSession session;
        [SerializeField] PlateView plate;
        [Tooltip("Zincirleme patlamanın her adımında perdenin artışı.")]
        [SerializeField] float cascadePitchStep = 0.08f;
        [SerializeField] float maxCascadePitch = 1.6f;

        BoardController Board => session.Board;

        void OnEnable()
        {
            Board.SwapStarted += OnSwap;
            Board.SwapRejected += OnRejected;
            Board.CellsCleared += OnCleared;
            Board.ComboTriggered += OnCombo;
            Board.SpecialCreated += OnSpecialCreated;
            Board.SpecialActivated += OnSpecialActivated;
            Board.MoldCleaned += OnMoldCleaned;
            Board.MoldSpread += OnMoldSpread;
            session.StateChanged += OnStateChanged;
            session.ResultReady += OnResultReady;
            if (plate != null) plate.IngredientArrived += OnArrived;
        }

        void OnDisable()
        {
            Board.SwapStarted -= OnSwap;
            Board.SwapRejected -= OnRejected;
            Board.CellsCleared -= OnCleared;
            Board.ComboTriggered -= OnCombo;
            Board.SpecialCreated -= OnSpecialCreated;
            Board.SpecialActivated -= OnSpecialActivated;
            Board.MoldCleaned -= OnMoldCleaned;
            Board.MoldSpread -= OnMoldSpread;
            session.StateChanged -= OnStateChanged;
            session.ResultReady -= OnResultReady;
            if (plate != null) plate.IngredientArrived -= OnArrived;
        }

        void OnSwap() => AudioManager.Play(Sfx.Swap);
        void OnRejected() => AudioManager.Play(Sfx.InvalidSwap);
        void OnCleared(int step) => AudioManager.Play(Sfx.Match, Mathf.Min(maxCascadePitch, 1f + step * cascadePitchStep));
        void OnArrived(IngredientData _) => AudioManager.Play(Sfx.CollectArrive);
        void OnSpecialCreated(Vector2Int _, SpecialKind __) => AudioManager.Play(Sfx.SpecialCreated);
        void OnMoldCleaned(Vector2Int _) => AudioManager.Play(Sfx.MoldClean);
        void OnMoldSpread(Vector2Int _) => AudioManager.Play(Sfx.MoldSpread);

        void OnCombo(Vector2Int _)
        {
            AudioManager.Play(Sfx.Combo);
            AudioManager.Vibrate();
        }

        void OnSpecialActivated(Vector2Int _, SpecialKind kind)
        {
            switch (kind)
            {
                case SpecialKind.KnifeHorizontal:
                case SpecialKind.KnifeVertical: AudioManager.Play(Sfx.Knife); break;
                case SpecialKind.Pot: AudioManager.Play(Sfx.Pot); break;
                case SpecialKind.Hat: AudioManager.Play(Sfx.Hat); break;
            }
            AudioManager.Vibrate();
        }

        void OnStateChanged(LevelState state)
        {
            if (state == LevelState.Won) { AudioManager.Play(Sfx.Win); AudioManager.Vibrate(); }
            else if (state == LevelState.OutOfMoves) AudioManager.Play(Sfx.OutOfMoves);
        }

        void OnResultReady(LevelState state)
        {
            if (state == LevelState.Won) AudioManager.Play(Sfx.Coin);
            else if (state == LevelState.Lost) AudioManager.Play(Sfx.Lose);
        }
    }
}
