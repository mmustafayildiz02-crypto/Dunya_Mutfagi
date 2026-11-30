using DunyaMutfagi.Core;
using UnityEngine;

namespace DunyaMutfagi.Kitchen
{
    /// <summary>
    /// Şef + tabak grubunu ekranın üst yarısında sabit bir ekran konumuna yerleştirir;
    /// böylece her ekran oranında tahtanın üstünde doğru yerde kalır.
    /// Kamera konumlandıktan sonra çalışır.
    /// </summary>
    [ExecuteAlways]
    [DefaultExecutionOrder(100)]
    public class KitchenAnchor : MonoBehaviour
    {
        [SerializeField] Camera targetCamera;
        [SerializeField] Transform board;

        [Tooltip("Grubun ekrandaki konumu (0-1).")]
        [SerializeField] Vector2 viewportPosition = new Vector2(0.5f, 0.74f);

        [Tooltip("Tahta düzlemine göre ek derinlik (pozitif = daha uzak).")]
        [SerializeField] float depthOffset = 1f;

        void LateUpdate()
        {
            if (targetCamera == null || board == null) return;
            float boardDistance = Vector3.Dot(board.position - targetCamera.transform.position, targetCamera.transform.forward);
            var p = targetCamera.ViewportToWorldPoint(new Vector3(viewportPosition.x, viewportPosition.y, boardDistance + depthOffset));
            if ((transform.position - p).sqrMagnitude > 1e-6f) transform.position = p;
        }
    }
}
