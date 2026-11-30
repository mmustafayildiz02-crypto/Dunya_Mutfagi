using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DunyaMutfagi.UI
{
    /// <summary>Butona basılınca hafifçe küçülür, bırakınca yaylanarak geri döner. Duraklatmada da çalışır.</summary>
    [RequireComponent(typeof(Selectable))]
    public class ButtonPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField, Range(0.7f, 1f)] float pressedScale = 0.9f;
        [Tooltip("Geri dönüş hızı.")]
        [SerializeField] float speed = 18f;

        Selectable selectable;
        Vector3 baseScale;
        float current = 1f;
        float velocity;
        bool pressed;

        void Awake()
        {
            selectable = GetComponent<Selectable>();
            baseScale = transform.localScale;
        }

        void OnDisable()
        {
            pressed = false;
            current = 1f;
            velocity = 0f;
            transform.localScale = baseScale;
        }

        public void OnPointerDown(PointerEventData _) => pressed = selectable.IsInteractable();
        public void OnPointerUp(PointerEventData _) => pressed = false;
        public void OnPointerExit(PointerEventData _) => pressed = false;

        void Update()
        {
            float target = pressed ? pressedScale : 1f;
            if (Mathf.Approximately(current, target) && Mathf.Abs(velocity) < 0.001f) return;

            // Basit yay: bırakınca hafifçe aşıp oturur
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            velocity += (target - current) * speed * speed * dt;
            velocity *= Mathf.Exp(-speed * 0.9f * dt);
            current += velocity * dt;
            if (Mathf.Abs(target - current) < 0.0005f && Mathf.Abs(velocity) < 0.01f)
            {
                current = target;
                velocity = 0f;
            }
            transform.localScale = baseScale * current;
        }
    }
}
