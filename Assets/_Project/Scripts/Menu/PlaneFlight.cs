using System.Collections;
using System.Collections.Generic;
using DunyaMutfagi.Data;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DunyaMutfagi.Menu
{
    /// <summary>
    /// Bitirilen ülkeden sıradaki ülkeye uçak yolculuğu: uçak küre üzerinde büyük daire rotasında,
    /// ortası yükselen bir kavisle uçar, arkasında kesik çizgili rota kalır; küre uçağı takip eder.
    /// Ekrana dokunmak uçuşu atlar. İnişte varılan ülkenin iğnesi zıplar.
    /// </summary>
    public class PlaneFlight : MonoBehaviour
    {
        [SerializeField] GlobeController globe;
        [Tooltip("Uçak modeli; burnu +Z'ye, üstü +Y'ye bakmalı. Gerçek model gelince bu alana bağlanır.")]
        [SerializeField] Transform plane;
        [Tooltip("Rota çizgisi (yerel uzayda, küre gövdesinin altında).")]
        [SerializeField] LineRenderer route;

        [Header("Uçuş")]
        [Tooltip("En kısa ve en uzun uçuşun süresi (sn); arada uçulan açıya göre ayarlanır.")]
        [SerializeField] Vector2 durationRange = new Vector2(1.8f, 3.2f);
        [Tooltip("Bu açıdan (derece) uzun uçuşlar en uzun süreyi alır.")]
        [SerializeField] float longFlightDegrees = 120f;
        [Tooltip("Kalkış ve inişte yüzeyden yükseklik.")]
        [SerializeField] float groundHeight = 0.06f;
        [Tooltip("Kısa ve uzun uçuşta kavisin en yüksek noktası (yüzeyden).")]
        [SerializeField] Vector2 arcHeightRange = new Vector2(0.15f, 0.45f);
        [Tooltip("Küre uçağı bu oranda geriden takip eder; uçak ekranda ilerliyormuş gibi görünür.")]
        [Range(0f, 0.5f)] [SerializeField] float globeLag = 0.18f;
        [SerializeField] float planeScale = 1f;
        [SerializeField] int routePoints = 48;

        [Header("İniş")]
        [SerializeField] float pinBounceScale = 1.5f;
        [SerializeField] float pinBounceDuration = 0.45f;

        public bool IsFlying { get; private set; }

        readonly List<Vector3> routeBuffer = new List<Vector3>();

        void Awake()
        {
            if (plane != null) plane.gameObject.SetActive(false);
            if (route != null)
            {
                route.useWorldSpace = false;
                route.positionCount = 0;
                route.enabled = false;
            }
        }

        /// <summary>Rotayı gizler (ör. tarif listesi açılınca).</summary>
        public void HideRoute()
        {
            if (route == null) return;
            route.positionCount = 0;
            route.enabled = false;
        }

        public IEnumerator Fly(WorldData.Country from, WorldData.Country to)
        {
            IsFlying = true;
            Vector3 a = WorldData.LatLonToDirection(from.latLon);
            Vector3 b = WorldData.LatLonToDirection(to.latLon);
            float angle = Vector3.Angle(a, b);
            float span = Mathf.Clamp01(angle / longFlightDegrees);
            float duration = Mathf.Lerp(durationRange.x, durationRange.y, span);
            float arc = Mathf.Lerp(arcHeightRange.x, arcHeightRange.y, span);

            // Önce kalkış ülkesi ekranın ortasına gelsin
            yield return globe.TurnToFace(a, 0.6f);

            if (route != null)
            {
                if (route.transform.parent != globe.Body) route.transform.SetParent(globe.Body, false);
                route.transform.localPosition = Vector3.zero;
                route.transform.localRotation = Quaternion.identity;
                route.transform.localScale = Vector3.one;
                route.positionCount = 0;
                route.enabled = true;
            }
            routeBuffer.Clear();
            if (plane != null)
            {
                plane.gameObject.SetActive(true);
                plane.localScale = Vector3.one * planeScale;
            }

            bool skipped = false;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                if (t > 0.1f && TappedThisFrame()) { skipped = true; break; }
                float k = t / duration;
                float p = Smooth(k);
                float g = Smooth(Mathf.Clamp01((k - globeLag) / (1f - globeLag)));
                globe.FaceDirection(Vector3.Slerp(a, b, g));
                PlacePlane(a, b, p, arc);
                AppendRoute(a, b, p, arc);
                yield return null;
            }

            globe.FaceDirection(b);
            if (skipped) FillRoute(a, b, arc);
            PlacePlane(a, b, 1f, arc);
            AppendRoute(a, b, 1f, arc);

            // İniş: uçak küçülüp kaybolur, iğne zıplar
            yield return ShrinkPlane(0.25f);
            yield return BouncePin(to.name);
            IsFlying = false;
        }

        Vector3 LocalPoint(Vector3 a, Vector3 b, float p, float arc)
        {
            Vector3 dir = Vector3.Slerp(a, b, p).normalized;
            float height = groundHeight + arc * Mathf.Sin(Mathf.PI * p);
            return dir * (globe.LocalRadius + height);
        }

        void PlacePlane(Vector3 a, Vector3 b, float p, float arc)
        {
            if (plane == null) return;
            Transform body = globe.Body;
            Vector3 here = LocalPoint(a, b, p, arc);
            Vector3 ahead = p < 0.99f ? LocalPoint(a, b, p + 0.01f, arc) : here + (here - LocalPoint(a, b, p - 0.01f, arc));
            Vector3 worldHere = body.TransformPoint(here);
            Vector3 forward = body.TransformPoint(ahead) - worldHere;
            Vector3 up = body.TransformDirection(here.normalized);
            plane.position = worldHere;
            if (forward.sqrMagnitude > 1e-8f) plane.rotation = Quaternion.LookRotation(forward, up);
        }

        void AppendRoute(Vector3 a, Vector3 b, float p, float arc)
        {
            if (route == null) return;
            // Rota yerden biraz yüksekte, uçağın biraz altında kalsın
            Vector3 point = LocalPoint(a, b, p, arc * 0.85f);
            if (routeBuffer.Count > 0 && (routeBuffer[routeBuffer.Count - 1] - point).sqrMagnitude < 0.0004f) return;
            routeBuffer.Add(point);
            route.positionCount = routeBuffer.Count;
            route.SetPositions(routeBuffer.ToArray());
        }

        void FillRoute(Vector3 a, Vector3 b, float arc)
        {
            if (route == null) return;
            routeBuffer.Clear();
            for (int i = 0; i <= routePoints; i++)
                routeBuffer.Add(LocalPoint(a, b, (float)i / routePoints, arc * 0.85f));
            route.positionCount = routeBuffer.Count;
            route.SetPositions(routeBuffer.ToArray());
        }

        IEnumerator ShrinkPlane(float duration)
        {
            if (plane == null) yield break;
            Vector3 start = plane.localScale;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                plane.localScale = Vector3.Lerp(start, Vector3.zero, t / duration);
                yield return null;
            }
            plane.gameObject.SetActive(false);
            plane.localScale = start;
        }

        IEnumerator BouncePin(string countryName)
        {
            Transform pin = FindDeep(globe.Body, "Pin_" + countryName);
            if (pin == null) yield break;
            Vector3 baseScale = pin.localScale;
            for (float t = 0f; t < pinBounceDuration; t += Time.deltaTime)
            {
                float k = t / pinBounceDuration;
                float s = 1f + (pinBounceScale - 1f) * Mathf.Sin(Mathf.PI * k) * (1f - 0.4f * k);
                pin.localScale = baseScale * s;
                yield return null;
            }
            pin.localScale = baseScale;
        }

        static Transform FindDeep(Transform root, string name)
        {
            foreach (Transform child in root)
            {
                if (child.name == name) return child;
                var found = FindDeep(child, name);
                if (found != null) return found;
            }
            return null;
        }

        static bool TappedThisFrame()
        {
            var pointer = Pointer.current;
            return pointer != null && pointer.press.wasPressedThisFrame;
        }

        static float Smooth(float k) => k * k * (3f - 2f * k);
    }
}
