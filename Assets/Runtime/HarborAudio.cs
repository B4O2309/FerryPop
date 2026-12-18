using System.Collections.Generic;
using UnityEngine;

namespace FerryPop
{
    internal sealed class HarborAudio
    {
        const string Key = "ferrypop.sound";
        static readonly int[] Notes = {0,2,4,7};
        readonly AudioSource music;
        readonly AudioSource[] voices = new AudioSource[10];
        readonly Dictionary<string,AudioClip> sounds = new Dictionary<string,AudioClip>();
        int channel;
        public bool Enabled { get; private set; }

        public HarborAudio(GameObject host)
        {
            foreach (var sound in Resources.LoadAll<AudioClip>("Audio"))
            {
                if (sound.loadState == AudioDataLoadState.Unloaded) sound.LoadAudioData();
                sounds.Add(sound.name,sound);
            }
            music = host.AddComponent<AudioSource>();
            music.loop = true;
            music.volume = .38f;
            music.clip = sounds["music"];
            for (int i=0;i<voices.Length;i++) voices[i]=host.AddComponent<AudioSource>();
            Enabled = PlayerPrefs.GetInt(Key,1) == 1;
        }

        public static float Pitch(int streak) => Mathf.Pow(2,Notes[Mathf.Clamp(streak,0,3)] / 12f);

        public void Toggle()
        {
            Enabled = !Enabled;
            PlayerPrefs.SetInt(Key, Enabled ? 1 : 0);
            PlayerPrefs.Save();
            if (!Enabled)
            {
                music.Stop();
                foreach (var voice in voices) voice.Stop();
            }
            else Play("click");
        }

        // Match the 370 ms engine envelope to the rolling phase, excluding steering.
        public void PlayDrive(float duration,int traffic=1) => Play("drive", playbackRate: Mathf.Clamp(.37f / duration, .75f, 1.85f), gain:1/Mathf.Sqrt(Mathf.Max(1,traffic)));

        public void Play(string name, int streak = 0, float playbackRate = 1f, float gain = 1f)
        {
            if (!Enabled) return;
            // First interaction unlocks browser audio.
            if (!music.isPlaying) music.Play();
            var voice = voices[channel++ % voices.Length];
            voice.pitch = Pitch(streak) * playbackRate;
            voice.clip = sounds[name];
            voice.volume = gain*(name == "drive" ? .507f : .78f);
            voice.Play();
        }
    }
}
