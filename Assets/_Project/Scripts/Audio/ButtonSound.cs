using DunyaMutfagi.Data;
using UnityEngine;
using UnityEngine.UI;

namespace DunyaMutfagi.Audio
{
    /// <summary>Butona basılınca tıklama sesi. AudioManager sahne yüklenince bütün butonlara ekler.</summary>
    [RequireComponent(typeof(Button))]
    public class ButtonSound : MonoBehaviour
    {
        void Awake() => GetComponent<Button>().onClick.AddListener(() => AudioManager.Play(Sfx.Button));
    }
}
