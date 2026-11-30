using UnityEngine;

namespace DunyaMutfagi.Menu
{
    /// <summary>Kürenin etrafında yavaşça süzülen bulutlar gibi sürekli dönen objeler için.</summary>
    public class SlowSpin : MonoBehaviour
    {
        [SerializeField] Vector3 axis = Vector3.up;
        [SerializeField] float degreesPerSecond = 8f;
        [Tooltip("Hafif aşağı-yukarı süzülme.")]
        [SerializeField] float bobAmount = 0.08f;
        [SerializeField] float bobSpeed = 0.8f;

        Vector3 basePos;

        void Awake() => basePos = transform.localPosition;

        void Update()
        {
            transform.Rotate(axis, degreesPerSecond * Time.deltaTime, Space.Self);
            transform.localPosition = basePos + Vector3.up * Mathf.Sin(Time.time * bobSpeed) * bobAmount;
        }
    }
}
