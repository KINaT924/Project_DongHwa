using System.Collections.Generic;
using UnityEngine;

namespace DongHwa.Common
{
    // Keep one non-spatial bus with the active camera. Leaving the scene cuts its tails.
    public static class GameSound
    {
        static readonly Dictionary<string, AudioClip> Clips = new();
        static readonly Dictionary<string, float> Last = new();
        static readonly AudioSource[] Channels = new AudioSource[10];
        static Camera owner;
        static int cursor;
        public static float Gain { get; set; } = 1;

        // Local verification flag. Never touches saved preferences or system volume.
        static readonly bool SilentSession = System.Array.Exists(System.Environment.GetCommandLineArgs(),
            arg => arg.Equals("-donghwaMute", System.StringComparison.OrdinalIgnoreCase));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void SilenceForInspection()
        {
            if (!SilentSession) return;
            AudioListener.volume = 0f;
            Debug.Log("[DongHwa] Silent session, listener=" + AudioListener.volume);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            owner = null;
            cursor = 0;
            Clips.Clear();
            Last.Clear();
            System.Array.Clear(Channels, 0, Channels.Length);
        }

        // Limit identical transients on simultaneous multi-target hits.
        public static AudioSource Play(string cue, float volume = .65f, float pitch = 1f)
        {
            var camera = Camera.main;
            if (!camera) return null;
            if (owner != camera)
            {
                Reset();
                owner = camera;
                if (!camera.GetComponent<AudioListener>() && !Object.FindFirstObjectByType<AudioListener>())
                    camera.gameObject.AddComponent<AudioListener>();
            }
            float time = Time.unscaledTime;
            if (Last.TryGetValue(cue, out float previous) && time - previous < .046f) return null;
            if (!Clips.TryGetValue(cue, out var sound))
                Clips[cue] = sound = Resources.Load<AudioClip>("Sounds/" + cue);
            if (!sound) return null;
            Last[cue] = time;

            for (int i = 0; i < Channels.Length; i++)
            {
                cursor = (cursor + 1) % Channels.Length;
                if (!Channels[cursor] || !Channels[cursor].isPlaying) break;
            }
            var source = Channels[cursor];
            if (!source)
            {
                var speaker = new GameObject("One-shot");
                speaker.transform.SetParent(camera.transform, false);
                source = Channels[cursor] = speaker.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0;
            }
            source.clip = sound;
            source.volume = SilentSession ? 0f : Mathf.Clamp01(volume*Gain);
            source.pitch = pitch;
            source.Play();
            return source;
        }
    }
}
