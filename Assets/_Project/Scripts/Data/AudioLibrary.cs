using System;
using System.Collections.Generic;
using UnityEngine;

namespace DunyaMutfagi.Data
{
    public enum Sfx
    {
        Swap,
        InvalidSwap,
        Match,
        Knife,
        Pot,
        Hat,
        Combo,
        SpecialCreated,
        CollectArrive,
        Win,
        Lose,
        OutOfMoves,
        Coin,
        Button,
        MoldClean,
        MoldSpread,
    }

    public enum Music { Menu, Game }

    /// <summary>
    /// Oyunun tüm sesleri (GDD 7: ses entegrasyonu Game Designer'da). Klipler Inspector'dan takılır;
    /// boş yuvalar sessizce atlanır. Resources/AudioLibrary konumunda durmalıdır.
    /// </summary>
    [CreateAssetMenu(fileName = "AudioLibrary", menuName = "Dunya Mutfagi/Audio Library")]
    public class AudioLibrary : ScriptableObject
    {
        [Serializable]
        public class SfxEntry
        {
            public Sfx id;
            [Tooltip("Birden fazla klip verilirse her seferinde rastgele biri çalar.")]
            public AudioClip[] clips = new AudioClip[0];
            [Range(0f, 1f)] public float volume = 1f;
            [Tooltip("Tekrar hissini azaltmak için rastgele perde sapması.")]
            [Range(0f, 0.3f)] public float pitchVariance = 0.05f;
        }

        [Serializable]
        public class MusicEntry
        {
            public Music id;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume = 0.6f;
        }

        public List<SfxEntry> sfx = new List<SfxEntry>();
        public List<MusicEntry> music = new List<MusicEntry>();

        public SfxEntry Get(Sfx id) => sfx.Find(e => e.id == id);
        public MusicEntry Get(Music id) => music.Find(e => e.id == id);
    }
}
