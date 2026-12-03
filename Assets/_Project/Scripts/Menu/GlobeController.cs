using System;
using System.Collections;
using System.Collections.Generic;
using DunyaMutfagi.Data;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace DunyaMutfagi.Menu
{
    /// <summary>
    /// Ana menü küresi (GDD 3): parmakla her yöne döndürme + atalet, boşta yavaş dönüş,
    /// ekran ortasına gelen kıtayı parlatma, kıtaya dokunarak seçim, panel açılınca geri çekilme.
    /// </summary>
    public class GlobeController : MonoBehaviour
    {
        [SerializeField] Camera cam;
        [SerializeField] WorldData world;
        [Tooltip("Döndürülen küre gövdesi (kıtalar bunun altında).")]
        [SerializeField] Transform globe;
        [SerializeField] float radius = 2.2f;
        [SerializeField] List<ContinentView> continents = new List<ContinentView>();

        [Header("Döndürme")]
        [SerializeField] float degreesPerScreenWidth = 220f;
        [SerializeField] float inertiaDamping = 3.5f;
        [SerializeField] float idleSpinSpeed = 6f;
        [SerializeField] float idleDelay = 2.5f;
        [SerializeField] float tapMaxPixels = 18f;

        [Header("Ülke önceliği")]
        [Tooltip("Dokunulan nokta bir ülkeye bu açıdan (derece) yakınsa, kıta merkezi yerine o ülkenin kıtası seçilir.")]
        [SerializeField] float countryPickDegrees = 8f;
        [Tooltip("Ekran ortasına bu açıdan (derece) yakın bir ülke varsa, parlayan kıta o ülkenin kıtası olur.")]
        [SerializeField] float countryFocusDegrees = 10f;

        [Header("Geri çekilme")]
        [SerializeField] Vector3 pulledBackOffset = new Vector3(0f, 1.6f, 3.5f);
        [SerializeField] float pullDuration = 0.45f;

        /// <summary>Ekran ortasındaki kıta değiştiğinde.</summary>
        public event Action<ContinentView> FocusedChanged;
        /// <summary>Oyuncu bir kıtaya dokunduğunda.</summary>
        public event Action<ContinentView> ContinentTapped;

        public ContinentView Focused { get; private set; }
        public bool InputEnabled { get; set; } = true;
        public WorldData World => world;

        /// <summary>Küreyi kod yönetiyor (ör. uçak uçuşu): dokunma ve boşta dönme durur.</summary>
        public bool Scripted { get; set; }
        /// <summary>Döndürülen küre gövdesi; ülke iğneleri bunun altında.</summary>
        public Transform Body => globe;
        /// <summary>Küre yüzeyinin gövdenin yerel uzayındaki yarıçapı.</summary>
        public float LocalRadius => radius * transform.lossyScale.x / globe.lossyScale.x;

        Vector3 homePosition;
        Vector2 angularVelocity; // derece/sn (x: yatay sürükleme, y: dikey)
        Vector2 pressPos, lastPos;
        bool pressing, dragged;
        float lastInteraction;
        Coroutine moveRoutine;

        // Kıta sınırındaki ülkeler (ör. Fas, Avrupa merkezine Afrika merkezinden yakın) doğru kıtayı açsın diye
        readonly List<(Vector3 direction, ContinentView continent)> countryAnchors = new List<(Vector3, ContinentView)>();

        void Awake()
        {
            if (cam == null) cam = Camera.main;
            homePosition = transform.position;
            foreach (var c in continents)
            {
                c.Init(world);
                foreach (var country in world.continents[c.ContinentIndex].countries)
                    countryAnchors.Add((WorldData.LatLonToDirection(country.latLon), c));
            }
        }

        /// <summary>Yerel yöne verilen açıdan daha yakın olan en yakın ülkenin kıtası; yoksa null.</summary>
        ContinentView NearestCountryContinent(Vector3 localDirection, float maxDegrees)
        {
            ContinentView best = null;
            float bestAngle = maxDegrees;
            foreach (var (direction, continent) in countryAnchors)
            {
                float angle = Vector3.Angle(localDirection, direction);
                if (angle < bestAngle) { bestAngle = angle; best = continent; }
            }
            return best;
        }

        void Update()
        {
            if (Scripted)
            {
                pressing = false;
                angularVelocity = Vector2.zero;
                lastInteraction = Time.time;
                UpdateFocus();
                return;
            }

            HandleInput();

            if (!pressing)
            {
                if (angularVelocity.sqrMagnitude > 0.01f)
                {
                    Rotate(angularVelocity * Time.deltaTime);
                    angularVelocity = Vector2.Lerp(angularVelocity, Vector2.zero, inertiaDamping * Time.deltaTime);
                }
                else if (Time.time - lastInteraction > idleDelay && moveRoutine == null)
                {
                    globe.Rotate(Vector3.up, -idleSpinSpeed * Time.deltaTime, Space.Self);
                }
            }

            UpdateFocus();
        }

        void HandleInput()
        {
            var pointer = Pointer.current;
            if (pointer == null) return;
            Vector2 pos = pointer.position.ReadValue();

            if (pointer.press.wasPressedThisFrame)
            {
                if (!InputEnabled || IsOverUI()) return;
                pressing = true;
                dragged = false;
                pressPos = lastPos = pos;
                angularVelocity = Vector2.zero;
                StopMove();
                lastInteraction = Time.time;
            }
            else if (pressing && pointer.press.isPressed)
            {
                Vector2 delta = pos - lastPos;
                lastPos = pos;
                if ((pos - pressPos).magnitude > tapMaxPixels) dragged = true;
                Vector2 deg = delta / Screen.width * degreesPerScreenWidth;
                Rotate(deg);
                if (Time.deltaTime > 0f) angularVelocity = Vector2.Lerp(angularVelocity, deg / Time.deltaTime, 0.5f);
                lastInteraction = Time.time;
            }
            else if (pressing && pointer.press.wasReleasedThisFrame)
            {
                pressing = false;
                lastInteraction = Time.time;
                if (!dragged)
                {
                    angularVelocity = Vector2.zero;
                    var tapped = PickContinent(pos);
                    if (tapped != null) ContinentTapped?.Invoke(tapped);
                }
            }
        }

        static bool IsOverUI() => EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        void Rotate(Vector2 degrees)
        {
            // Ekran eksenlerine göre döndür: yatay sürükleme kameranın yukarı ekseni, dikey sürükleme sağ ekseni etrafında
            globe.Rotate(cam.transform.up, -degrees.x, Space.World);
            globe.Rotate(cam.transform.right, degrees.y, Space.World);
        }

        void UpdateFocus()
        {
            Vector3 toCamera = -cam.transform.forward;
            ContinentView best = NearestCountryContinent(globe.InverseTransformDirection(toCamera), countryFocusDegrees);
            float bestDot = 0.55f; // yeterince önde değilse hiçbiri
            if (best == null)
            {
                foreach (var c in continents)
                {
                    float d = Vector3.Dot(globe.TransformDirection(c.LocalDirection), toCamera);
                    if (d > bestDot) { bestDot = d; best = c; }
                }
            }
            if (best == Focused) return;
            if (Focused != null) Focused.SetHighlighted(false);
            Focused = best;
            if (Focused != null) Focused.SetHighlighted(true);
            FocusedChanged?.Invoke(Focused);
        }

        ContinentView PickContinent(Vector2 screenPos)
        {
            var ray = cam.ScreenPointToRay(screenPos);
            Vector3 center = globe.position;
            float scaledRadius = radius * transform.lossyScale.x;
            // Işın-küre kesişimi
            Vector3 oc = ray.origin - center;
            float b = Vector3.Dot(oc, ray.direction);
            float c = oc.sqrMagnitude - scaledRadius * scaledRadius;
            float disc = b * b - c;
            if (disc < 0f) return null;
            Vector3 hit = ray.origin + ray.direction * (-b - Mathf.Sqrt(disc));
            Vector3 local = globe.InverseTransformDirection((hit - center).normalized);

            var byCountry = NearestCountryContinent(local, countryPickDegrees);
            if (byCountry != null) return byCountry;

            ContinentView best = null;
            float bestAngle = float.MaxValue;
            foreach (var cv in continents)
            {
                float angle = Vector3.Angle(local, cv.LocalDirection);
                if (angle < cv.PickRadiusDegrees && angle < bestAngle) { bestAngle = angle; best = cv; }
            }
            return best;
        }

        /// <summary>Kıtayı yumuşakça kameranın karşısına döndürür.</summary>
        public void FocusOn(ContinentView continent)
        {
            StopMove();
            angularVelocity = Vector2.zero;
            moveRoutine = StartCoroutine(RotateTo(continent));
        }

        /// <summary>Küre rotasyonu: yerel yön kameraya bakar, kürenin kuzeyi ekranda yukarıda kalır.</summary>
        public Quaternion RotationFacing(Vector3 localDirection)
        {
            Vector3 toCamera = -cam.transform.forward;
            return Quaternion.LookRotation(toCamera, cam.transform.up)
                   * Quaternion.Inverse(Quaternion.LookRotation(localDirection, Vector3.up));
        }

        /// <summary>Küreyi anında, verilen yerel yön kameraya bakacak şekilde döndürür (kuzey yukarıda).</summary>
        public void FaceDirection(Vector3 localDirection)
        {
            StopMove();
            angularVelocity = Vector2.zero;
            globe.rotation = RotationFacing(localDirection);
        }

        /// <summary>Küreyi yumuşakça, verilen yerel yön kameraya bakacak şekilde döndürür (kuzey yukarıda).</summary>
        public void FocusOnDirection(Vector3 localDirection, float duration = 0.5f)
        {
            StopMove();
            angularVelocity = Vector2.zero;
            moveRoutine = StartCoroutine(RotateToRotation(RotationFacing(localDirection), duration));
        }

        /// <summary>FocusOnDirection'ın beklenebilir hali.</summary>
        public IEnumerator TurnToFace(Vector3 localDirection, float duration)
        {
            FocusOnDirection(localDirection, duration);
            while (moveRoutine != null) yield return null;
        }

        IEnumerator RotateToRotation(Quaternion target, float duration)
        {
            Quaternion start = globe.rotation;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                globe.rotation = Quaternion.Slerp(start, target, k * k * (3f - 2f * k));
                yield return null;
            }
            globe.rotation = target;
            lastInteraction = Time.time + 999f; // seçimden sonra boşta dönme olmasın
            moveRoutine = null;
        }

        /// <summary>Panel açılınca küreyi geri/yukarı çeker; kapanınca yerine getirir.</summary>
        public void SetPulledBack(bool pulledBack)
        {
            InputEnabled = !pulledBack;
            StartCoroutine(MoveTo(pulledBack ? homePosition + pulledBackOffset : homePosition));
        }

        IEnumerator RotateTo(ContinentView continent)
        {
            Quaternion start = globe.rotation;
            Vector3 current = globe.TransformDirection(continent.LocalDirection);
            Quaternion target = Quaternion.FromToRotation(current, -cam.transform.forward) * start;
            for (float t = 0; t < 0.5f; t += Time.deltaTime)
            {
                float k = t / 0.5f;
                globe.rotation = Quaternion.Slerp(start, target, k * k * (3f - 2f * k));
                yield return null;
            }
            globe.rotation = target;
            lastInteraction = Time.time + 999f; // seçimden sonra boşta dönme olmasın
            moveRoutine = null;
        }

        IEnumerator MoveTo(Vector3 target)
        {
            Vector3 start = transform.position;
            for (float t = 0; t < pullDuration; t += Time.deltaTime)
            {
                float k = t / pullDuration;
                transform.position = Vector3.Lerp(start, target, k * k * (3f - 2f * k));
                yield return null;
            }
            transform.position = target;
            if (target == homePosition) lastInteraction = Time.time;
        }

        void StopMove()
        {
            if (moveRoutine != null) StopCoroutine(moveRoutine);
            moveRoutine = null;
        }
    }
}
