using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DunyaMutfagi.Flow
{
    /// <summary>
    /// Sahne geçişlerinde ekranı kısa süre karartıp açar. Kendini ilk kullanımda kurar ve sahneler arasında yaşar;
    /// sahneye eklenmesi gerekmez. Geçiş sırasında dokunuşları engeller.
    /// </summary>
    public class SceneFader : MonoBehaviour
    {
        const float FadeTime = 0.25f;

        static SceneFader instance;

        Image curtain;
        bool busy;

        public static void LoadScene(string sceneName)
        {
            if (!Application.isPlaying) { SceneManager.LoadScene(sceneName); return; }
            if (instance == null) Create();
            if (instance.busy) return; // çift tıklamada ikinci yükleme yapılmasın
            instance.StartCoroutine(instance.FadeAndLoad(sceneName));
        }

        static void Create()
        {
            var go = new GameObject("SceneFader");
            DontDestroyOnLoad(go);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            go.AddComponent<GraphicRaycaster>();

            var img = new GameObject("Curtain", typeof(RectTransform)).AddComponent<Image>();
            img.transform.SetParent(go.transform, false);
            var rt = img.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            img.color = new Color(0f, 0f, 0f, 0f);
            img.raycastTarget = false;

            instance = go.AddComponent<SceneFader>();
            instance.curtain = img;
        }

        IEnumerator FadeAndLoad(string sceneName)
        {
            busy = true;
            curtain.raycastTarget = true;
            yield return Fade(0f, 1f);

            var op = SceneManager.LoadSceneAsync(sceneName);
            while (!op.isDone) yield return null;
            yield return null; // yeni sahnenin ilk karesi çizilsin

            yield return Fade(1f, 0f);
            curtain.raycastTarget = false;
            busy = false;
        }

        IEnumerator Fade(float from, float to)
        {
            for (float t = 0f; t < FadeTime; t += Time.unscaledDeltaTime)
            {
                curtain.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, t / FadeTime));
                yield return null;
            }
            curtain.color = new Color(0f, 0f, 0f, to);
        }
    }
}
