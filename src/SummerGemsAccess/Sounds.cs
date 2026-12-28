using System;
using System.Collections.Generic;
using UnityEngine;

namespace SummerGemsAccess
{
    // The mod's few short sounds, made here from plain tones (no sound files).
    internal class Sounds : MonoBehaviour
    {
        private const int Rate = 44100;
        private static AudioSource[] _voices;
        private static int _next;
        private static AudioClip _ahead, _behind, _line, _point, _bump, _arrive, _found;

        private void Awake()
        {
            _voices = new AudioSource[6];
            for (int i = 0; i < _voices.Length; i++)
            {
                _voices[i] = gameObject.AddComponent<AudioSource>();
                _voices[i].spatialBlend = 0f; _voices[i].playOnAwake = false; _voices[i].ignoreListenerPause = true;
            }
            Make();
            // Plugging in a headset empties sounds made in code: make them again.
            AudioSettings.OnAudioConfigurationChanged += changed => { try { Make(); } catch (Exception e) { Plugin.Log.LogError("Sounds: " + e); } };
        }

        private static void Make()
        {
            _ahead = Tone("ahead", 0.09f, t => Sine(t, 880f) + 0.3f * Sine(t, 1760f));
            _behind = Tone("behind", 0.11f, t => Sine(t, 440f));
            _line = Tone("line", 0.07f, t => Sine(t, 1320f) + 0.4f * Sine(t, 2640f));
            _point = Tone("point", 0.16f, t => t < 0.07f ? Sine(t, 988f) : Sine(t, 1319f));
            _bump = Tone("bump", 0.12f, t => Sine(t, 95f) + 0.6f * Sine(t, 63f));
            _arrive = Tone("arrive", 0.3f, t => t < 0.1f ? Sine(t, 784f) : t < 0.2f ? Sine(t, 988f) : Sine(t, 1175f));
            _found = Tone("found", 0.14f, t => t < 0.06f ? Sine(t, 660f) : Sine(t, 880f));
        }

        private static float Sine(float t, float hz) { return Mathf.Sin(2f * Mathf.PI * hz * t); }

        private static AudioClip Tone(string name, float seconds, Func<float, float> wave)
        {
            var data = new float[(int)(seconds * Rate)];
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate, edge = Mathf.Min(1f, Mathf.Min(t / 0.004f, (seconds - t) / 0.02f));
                data[i] = wave(t) * edge * Mathf.Exp(-4f * t / seconds) * 0.5f;
            }
            AudioClip c = AudioClip.Create("access-" + name, data.Length, 1, Rate, false);
            c.SetData(data, 0);
            return c;
        }

        public static int Played;   // for the tests
        private static void Play(AudioClip c, float volume, float pan = 0f)
        {
            if (_voices == null || volume <= 0f) return;
            Played++;
#if DEV_TOOLS
            Dev.DevServer.Heard.Add(new KeyValuePair<float, string>(Time.unscaledTime, "~" + c.name.Replace("access-", "") + (Mathf.Abs(pan) < 0.2f ? "" : pan < 0 ? " left" : " right")));
#endif
            AudioSource v = _voices[_next = (_next + 1) % _voices.Length];
            v.clip = c; v.volume = volume; v.panStereo = Mathf.Clamp(pan, -1f, 1f); v.Play();
        }

        private static float Volume(int setting) { return setting == 0 ? 0f : setting == 1 ? 0.25f : setting == 2 ? 0.5f : 0.9f; }
        private static float BeaconVolume => Volume(Settings.Beacon.Index);
        // In the glossary a sound is heard even when the beacon is off.
        private static float ExampleVolume => Volume(Mathf.Max(1, Settings.Beacon.Index));

        // From the direction of the next point: brighter when it's straight ahead, dull behind.
        // Always the same way as the word that was said: word is the eighth of the circle it names, 0 for forward.
        public static void Beacon(float bearing, int word)
        {
            float a = Mathf.Abs(bearing), pan = Mathf.Sin(bearing * Mathf.Deg2Rad);
            if (word == 0 && a < 45f) { Play(_line, BeaconVolume, a < 12f ? 0f : pan); return; }
            if (word > 0 && word != 4) { float side = word < 4 ? 1f : -1f; pan = side * Mathf.Max(0.4f, pan * side); }
            Play(word >= 3 && word <= 5 ? _behind : _ahead, BeaconVolume, pan);
        }

        public static void Point() { Play(_point, BeaconVolume); }
        public static void Arrive() { Play(_arrive, 0.6f); }
        public static void Found() { Play(_found, 0.5f); }
        public static void Bump() { Play(_bump, 0.9f); }

        // ---- The sound glossary in the mod's settings: each sound, what it means, and an example ----

        public static readonly string[] Names =
        {
            "Guide beacon, to one side", "Guide beacon, straight on", "Guide beacon, behind you", "Point reached", "Arrived", "Something in reach", "Bump",
        };

        public static readonly string[] Meanings =
        {
            "A bright double tone from your left or right: the way goes on that side. Walk toward it; the view turns with you. The beeps come faster as you get closer.",
            "A short, high tick: keep walking forward. If it leans to one side, the way drifts a little to that side.",
            "A low, dull beep from one side: the way is behind you, on that side. Walk back and to that side, and the view turns round after you.",
            "Two quick notes going up: you reached a point on the way. The beacon now leads to the next one.",
            "Three notes going up: you've arrived. Let go of the walking keys or the stick, or you'll run past.",
            "Two soft notes, low then high: a gem is close enough to pick up, or you've come to a landmark. Its name is said next.",
            "A low thud: you're walking against something. If you keep on, it repeats.",
        };

        public static void Example(int i)
        {
            Later.Clear(); float v = ExampleVolume;
            switch (i)
            {
                case 0: Play(_ahead, v, -0.8f); After(0.5f, () => Play(_ahead, v, -0.8f)); After(1.1f, () => Play(_ahead, v, 0.8f)); After(1.6f, () => Play(_ahead, v, 0.8f)); break;
                case 1: Play(_line, v); After(0.4f, () => Play(_line, v)); break;
                case 2: Play(_behind, v); After(0.6f, () => Play(_behind, v)); break;
                case 3: Play(_point, v); break;
                case 4: Arrive(); break;
                case 5: Found(); break;
                case 6: Bump(); break;
            }
        }

        public static void Quiet() { Later.Clear(); }

        private static readonly List<KeyValuePair<float, Action>> Later = new List<KeyValuePair<float, Action>>();
        private static void After(float seconds, Action a) { Later.Add(new KeyValuePair<float, Action>(Time.unscaledTime + seconds, a)); }

        // The game stands still while the settings are open, so examples go by the real clock.
        private void Update()
        {
            for (int i = Later.Count - 1; i >= 0; i--)
                if (Time.unscaledTime >= Later[i].Key) { Action a = Later[i].Value; Later.RemoveAt(i); a(); }
        }
    }
}
