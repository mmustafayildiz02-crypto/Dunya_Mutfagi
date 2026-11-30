using System.Collections;
using DunyaMutfagi.Gameplay;
using UnityEngine;

namespace DunyaMutfagi.Kitchen
{
    /// <summary>
    /// Şef yer tutucusunun basit animasyonları (GDD 8.A: idle nefes alma + sevinç).
    /// 3D Artist'in rig'li modeli gelince bunun yerini Animator alacak.
    /// </summary>
    public class ChefView : MonoBehaviour
    {
        [SerializeField] LevelSession session;
        [Tooltip("Nefes alma ve zıplama uygulanacak gövde (tabak da bunun altında olmalı).")]
        [SerializeField] Transform body;

        [Header("Idle")]
        [SerializeField] float breatheSpeed = 2.2f;
        [SerializeField] float breatheAmount = 0.025f;

        [Header("Sevinç")]
        [SerializeField] int jumpCount = 3;
        [SerializeField] float jumpHeight = 0.5f;
        [SerializeField] float jumpDuration = 0.35f;

        Vector3 basePos;
        Vector3 baseScale;
        float jumpOffset;

        void Awake()
        {
            basePos = body.localPosition;
            baseScale = body.localScale;
        }

        void OnEnable() => session.StateChanged += OnStateChanged;
        void OnDisable() => session.StateChanged -= OnStateChanged;

        void Update()
        {
            float s = Mathf.Sin(Time.time * breatheSpeed);
            body.localScale = new Vector3(baseScale.x * (1f - s * breatheAmount * 0.5f), baseScale.y * (1f + s * breatheAmount), baseScale.z);
            body.localPosition = basePos + Vector3.up * jumpOffset;
        }

        void OnStateChanged(LevelState state)
        {
            StopAllCoroutines();
            jumpOffset = 0f;
            if (state == LevelState.Won) StartCoroutine(Celebrate());
        }

        IEnumerator Celebrate()
        {
            for (int i = 0; i < jumpCount; i++)
            {
                for (float t = 0; t < jumpDuration; t += Time.deltaTime)
                {
                    float k = t / jumpDuration;
                    jumpOffset = 4f * k * (1f - k) * jumpHeight;
                    yield return null;
                }
                jumpOffset = 0f;
            }
        }
    }
}
