using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using SummerGemsAccess.Speech;
using UnityEngine;

namespace SummerGemsAccess
{
    // What happens without the player: new scenes, the short films, the nights with their picture bubbles, and what
    // picking up a gem changes. Runs first each frame.
    [DefaultExecutionOrder(-500)]
    internal class Story : MonoBehaviour
    {
        // What's going on now, for the describe key, where nothing can be chosen.
        public static string Now { get; private set; }

        private KeyValuePair<float, string>[] _lines; private int _line;
        private RandomizeEmoji[] _bubbles; private readonly Dictionary<RandomizeEmoji, Sprite> _shown = new Dictionary<RandomizeEmoji, Sprite>();
        private readonly List<string> _leo = new List<string>(), _mara = new List<string>(); private float _tellAt;
        private bool _filled, _wasOn; private Gem _reach; private float _reachAt; private int _left;
        internal static bool? Given;

        private void Update()
        {
            try
            {
                Pointer.Update();
                if (World.Update()) Begin();
                if (World.Player != null) { Beach(); return; }
                if (_lines != null && _line < _lines.Length && World.Since >= _lines[_line].Key)
                {
                    Now = _lines[_line++].Value;
                    if (Settings.Scenes.On) Tell.Queue(Now);
                }
                if (_bubbles != null && _bubbles.Length > 0) Bubbles();
                if (Given.HasValue)
                {
                    bool g = Given.Value; Given = null;
                    Now = g ? "Leo has a letter for Mara too: a pale pink envelope with a yellow star. The two letters float past each other and change places. Then the view draws back over the bay, under a crescent moon." : "The letter has faded away. Mara and Leo look out over the sea together.";
                    if (Settings.Scenes.On) { if (g) Tell.Now(Now); else Tell.Queue(Now); } else Tell.Now(g ? "Letter given." : "The letter has faded away.");
                }
            }
            catch (Exception e) { Plugin.Log.LogError("Story: " + e); }
        }

        private void Begin()
        {
            Now = null; _lines = null; _line = 0; _bubbles = null; _shown.Clear(); _leo.Clear(); _mara.Clear(); _filled = _wasOn = false; _reach = null; Given = null;
            if (World.Day == 1 && World.Player != null) FreshStart.Clear();
            Guide.Stop(null); Scanner.Reset(); Ground.Clear(); StopAllCoroutines(); OnceEach.Done.Clear(); Menus.NewScene();
            if (Texts.Scenes.TryGetValue(World.Scene, out KeyValuePair<float, string>[] l)) _lines = l;
            else if (World.Scene.EndsWith("_Night"))
            {
                _lines = Texts.Night; _tellAt = Settings.Scenes.On ? 7f : 3f;
                _bubbles = FindObjectsOfType<RandomizeEmoji>();
                foreach (RandomizeEmoji b in _bubbles) _shown[b] = b.GetComponent<SpriteRenderer>().sprite;
            }
        }

        // ---- The beach ----

        private void Beach()
        {
            if (!_filled)
            {
                if (World.Since < 0.3f || !World.OnBeach) return;
                _filled = true; World.Fill(); _left = World.GemsLeft; _wasOn = true; StartCoroutine(Ground.Measure(World.Feet));
                string say = "Day " + World.Day + ", on the beach. Find three gems. ";
                if (World.Day == 1) say += Controls.F("Walk with {walk}. " + Texts.Turning + "{list} goes through what's around you, {guide} guides you there. ");
                if (Settings.Scenes.On) say += World.Day == 1 ? Texts.Start + " " + Texts.Beach + " You are " + Texts.Mara : "The sun is out, and Leo sits on the big rock by the water. " + Texts.Start;
                Tell.Queue(say);
                return;
            }
            // Back from the close look at a gem.
            if (World.OnBeach && !_wasOn && _left != World.GemsLeft)
            {
                _left = World.GemsLeft; Scanner.Reset();
                Tell.Queue(_left == 0 ? "That was the last one." : "Back on the beach. " + (_left == 1 ? "1 gem" : _left + " gems") + " left.");
            }
            _wasOn = World.OnBeach;
            if (!World.Walking) return;
            Gem now = World.Gems.FirstOrDefault(g => g != null && g.gameObject.activeInHierarchy && g.GetComponent<Interactable>().canInteract);
            if (now != _reach && Time.time - _reachAt > 0.1f)
            {
                // Run past without the guide: say so, or Space finds nothing and nobody knows why.
                if (now == null && _reach != null && _reach.gameObject.activeInHierarchy && Settings.Nearby.On && Guide.Target?.Gem != _reach && !Guide.JustArrived && !Guide.Returning)
                { Gem g = _reach; Target t = World.Targets.FirstOrDefault(x => x.Gem == g); if (t != null) Tell.Now("Past " + Guide.The(t) + ". " + World.Metres(World.Distance(t.Position)) + ", " + World.Way(t.Position) + "."); }
                _reach = now; _reachAt = Time.time; if (now != null) Scanner.Met = World.Targets.FirstOrDefault(t => t.Gem == now);
                if (now != null && Settings.Nearby.On && Guide.Target?.Gem != now && !Guide.JustArrived)
                {
                    Sounds.Found();
                    Walk.Keep("The " + Texts.GemName(World.Model(now)) + " is in reach.");
                    Tell.Queue(Texts.InReach(Texts.GemName(World.Model(now))));
                }
            }
            if (now == _reach) _reachAt = Time.time;
            if (Keys.Pick)
            {
                if (now != null) now.GetComponent<Interactable>().OnInteract();
                else { Target t = Scanner.List(Group.Gems).FirstOrDefault(); bool leo = World.Targets.Any(x => x.Group == Group.People && World.Distance(x.Side) < x.Near); Tell.Now((leo ? "Leo is just enjoying the view: there's nothing to do with him here." : "Nothing in reach.") + (t == null ? "" : " Nearest gem: " + Scanner.Line(t))); }
            }
        }

        // ---- The bubbles ----

        // A new picture appears about every second, faster than it can be said, so a few are said together.
        private void Bubbles()
        {
            foreach (RandomizeEmoji b in _bubbles)
            {
                if (b == null) continue;
                Sprite s = b.GetComponent<SpriteRenderer>().sprite;
                if (s == null || s == _shown[b]) continue;
                _shown[b] = s; (b.isPlayer ? _mara : _leo).Add(Texts.Picture(s.name));
            }
            if (World.Since < _tellAt || _leo.Count + _mara.Count == 0) return;
            _tellAt = World.Since + 4.3f;
            string say = (_leo.Count > 0 ? "Leo: " + string.Join(", ", _leo.ToArray()) + ". " : "") + (_mara.Count > 0 ? "Mara: " + string.Join(", ", _mara.ToArray()) + "." : "");
            _leo.Clear(); _mara.Clear();
            if (Settings.Bubbles.On) Tell.Queue(say);
        }
    }

    // The game keeps the gems and letters of the last time through when it's played again without closing it, and its end
    // screen then breaks. A new first day starts with nothing.
    internal static class FreshStart
    {
        public static void Clear()
        {
            var m = (PickedUpGemsManager)AccessTools.Field(typeof(PickedUpGemsManager), "instance").GetValue(null);
            if (m == null) return;
            m.pickedUpGems.Clear(); m.hasGivenLetter.Clear(); m.letterOptions.Clear();
        }
    }

    // Played again without closing it, the game fills its pot of gems only after day 1's have been taken out, so they could
    // turn up again on day 2 or 3. Here the pot is filled just before, as it is the first time.
    [HarmonyPatch(typeof(GemSpawner), "Start")]
    internal static class FreshGems
    {
#if DEV_TOOLS
        internal static bool Off;
#endif
        private static void Prefix()
        {
#if DEV_TOOLS
            if (Off) return;
#endif
            GemListMaintainer m = GemListMaintainer.Instance;
            if (m == null || UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex != 3) return;
            GameObject[] gems = ((GemDatabase)AccessTools.Field(typeof(GemListMaintainer), "gemDatabase").GetValue(m)).Gems;
            var pot = new System.Collections.Generic.Dictionary<GameObject, int>(); for (int i = 0; i < gems.Length; i++) pot[gems[i]] = i;
            AccessTools.Field(typeof(GemListMaintainer), "availableGems").SetValue(m, pot);
            AccessTools.Field(typeof(GemListMaintainer), "dbUpdated").SetValue(m, true);
        }
    }

    // The game asks for the mood of the last letter in a way that breaks when an evening's letter was ended with nothing
    // written, and the end screen then shows another night's letter. Every time it doesn't break, the answer is 0.
    [HarmonyPatch(typeof(PickedUpGemsManager), "GetLetterOption", new[] { typeof(int) })]
    internal static class LastLetter { private static bool Prefix(ref int __result) { __result = 0; return false; } }

    // Whether the letter was given is decided in the game; this only notes it.
    [HarmonyPatch(typeof(PickedUpGemsManager), "GiveLetter")]
    internal static class GivenPatch { private static void Postfix(bool value) { Story.Given = value; } }
}
