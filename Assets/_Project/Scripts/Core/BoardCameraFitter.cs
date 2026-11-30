using UnityEngine;

namespace DunyaMutfagi.Core
{
    /// <summary>
    /// Kamerayı, tahta ekranın alt yarısında kalacak ve her ekran oranında yatayda sığacak şekilde konumlar.
    /// Üst yarı şef ve tabak için boş bırakılır (GDD 4). 2.5D eğim tahtanın kendi X dönüşüyle verilir.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    public class BoardCameraFitter : MonoBehaviour
    {
        [SerializeField] Transform board;

        [Tooltip("Tahtanın kapladığı alan (dünya birimi), çerçeve dahil.")]
        [SerializeField] Vector2 boardSize = new Vector2(8.8f, 8.8f);

        [SerializeField, Range(20f, 60f)] float fieldOfView = 35f;

        [Tooltip("Tahta merkezinin ekrandaki dikey konumu (0 = alt, 1 = üst).")]
        [SerializeField, Range(0.1f, 0.5f)] float boardViewportY = 0.31f;

        [Tooltip("Ekran kenarlarında bırakılacak pay (viewport oranı).")]
        [SerializeField, Range(0f, 0.2f)] float sideMargin = 0.03f;
        [SerializeField, Range(0f, 0.2f)] float bottomMargin = 0.03f;

        Camera cam;
        float lastAspect = -1f;

        void OnEnable()
        {
            cam = GetComponent<Camera>();
            Fit();
        }

        void OnValidate() => lastAspect = -1f;

        void LateUpdate()
        {
            if (!Mathf.Approximately(cam.aspect, lastAspect)) Fit();
        }

        public void Fit()
        {
            if (board == null || cam == null) return;
            lastAspect = cam.aspect;

            cam.fieldOfView = fieldOfView;
            float tanV = Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad);
            float tanH = tanV * cam.aspect;

            // Yatayda sığdır
            float dWidth = (boardSize.x * 0.5f) / (tanH * (1f - 2f * sideMargin));
            // Dikeyde: merkezden alta kadar olan yarı yükseklik, ayrılan viewport payına sığmalı
            float dHeight = (boardSize.y * 0.5f) / (2f * tanV * Mathf.Max(0.05f, boardViewportY - bottomMargin));
            float distance = Mathf.Max(dWidth, dHeight);

            // Tahta merkezi ekranda boardViewportY'de görünsün diye kamerayı yukarı kaydır
            float lift = (0.5f - boardViewportY) * 2f * distance * tanV;

            transform.rotation = Quaternion.identity;
            transform.position = board.position + new Vector3(0f, lift, -distance);
        }
    }
}
