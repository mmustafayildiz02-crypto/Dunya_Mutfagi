using DunyaMutfagi.Gameplay;
using UnityEngine;

namespace DunyaMutfagi.Kitchen
{
    /// <summary>
    /// Şefin animasyonlarını yönetir (GDD 8.A: idle + sevinç). Hareketin kendisi Animator'dadır:
    /// Animations/Chef/Chef.controller → "Idle" (varsayılan, döngü) ve "Sevinc" (tek sefer, sonra Idle).
    /// 3D Artist'in rig'li modeli gelince yalnızca klipler değişir; bu kod aynı kalır.
    /// </summary>
    public class ChefView : MonoBehaviour
    {
        public const string IdleState = "Idle";
        public const string CelebrateTrigger = "Sevinc";

        static readonly int IdleHash = Animator.StringToHash(IdleState);
        static readonly int CelebrateHash = Animator.StringToHash(CelebrateTrigger);

        [SerializeField] LevelSession session;
        [Tooltip("Şefin Animator'ı (Controller'ında 'Idle' durumu ve 'Sevinc' trigger'ı olmalı).")]
        [SerializeField] Animator animator;

        void OnEnable()
        {
            session.StateChanged += OnStateChanged;
            session.Restarted += BackToIdle;
        }

        void OnDisable()
        {
            session.StateChanged -= OnStateChanged;
            session.Restarted -= BackToIdle;
        }

        void OnStateChanged(LevelState state)
        {
            if (state == LevelState.Won && HasController())
                animator.SetTrigger(CelebrateHash);
        }

        void BackToIdle()
        {
            if (!HasController()) return;
            animator.ResetTrigger(CelebrateHash);
            animator.Play(IdleHash, 0, 0f);
        }

        bool HasController() => animator != null && animator.runtimeAnimatorController != null;
    }
}
