using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using SummerGemsAccess.Speech;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SummerGemsAccess
{
    // One line of a list: what's said, and what choosing it does.
    internal class Item
    {
        public Func<string> Say, Look;
        public Action Do;
        public Action<int> Adjust;       // left and right, for volume
        public Func<Vector3> Point;      // where the pretend pointer rests while this is chosen
        public Item(Func<string> say, Action act = null) { Say = say; Do = act; }
        public Item(string say, Action act = null) { Say = () => say; Do = act; }
    }

    // Every screen of the game that is used with the mouse, as a list for the keyboard and the controller. Choosing
    // something presses the game's own button, or puts the pretend pointer on it and clicks, so the game does the rest.
    internal class Menus : MonoBehaviour
    {
        public static bool Open => _id != null;
        // The game's own menu was just left and is fading out; when it's gone, the game takes its pause back.
        public static bool Fading => Used.Contains("pause") || Used.Contains("confirm");
        public static bool Film => World.Scene.StartsWith("cutscene");
        public static bool Holding => _id != null && _id.StartsWith("card");   // a gem is shown up close
        public static bool OnTitle => _id == "title";
        public static string Intro { get; private set; }
        public static string Here => _items.Count > 1 ? Intro + " " + Focused() : Intro;   // the question, and what's chosen now
        public static string Picture { get; private set; }    // what the whole screen looks like

        private static string _id, _seen; private static float _seenAt;
        private static List<Item> _items = new List<Item>();
        private static int _at;
        private static Action _back;
        private static readonly Dictionary<string, int> Places = new Dictionary<string, int>();
        private static readonly HashSet<string> Used = new HashSet<string>();   // already answered in this scene
        private static string _asked, _ending;

        private static LetterWritingManager _write; private static GemSelection _pick; private static GiveLetter _give; private static NightLetterUI _reply;
        private static EndScreenTABS _end; private static StartMenu _start;
        internal static bool ReplyShown;

        public static void NewScene()
        {
            _write = FindObjectOfType<LetterWritingManager>(); _give = FindObjectOfType<GiveLetter>(); _reply = FindObjectOfType<NightLetterUI>();
            _end = FindObjectOfType<EndScreenTABS>(); _start = FindObjectOfType<StartMenu>();
            _pick = World.Player != null ? FindObjectOfType<GameManager>()?.gemSelectionScreen.GetComponent<GemSelection>() : null;
            _page = ""; Used.Clear(); Places.Clear(); ReplyShown = false; _ending = null; _id = _seen = null; Pointer.Leave();
            // Unity's own arrow-key navigation would press buttons a second time.
            foreach (EventSystem e in FindObjectsOfType<EventSystem>()) e.sendNavigationEvents = false;
        }

        private void Update()
        {
            try
            {
                if (SettingsMenu.HoldsKeys) return;
                if (Pointer.Busy) { if (_id != null && _items.Count > 0 && _items[_at].Point != null) Pointer.Rest(_items[_at].Point()); return; }   // a click is on its way
                string id = Detect();
                if (id != _seen) { _seen = id; _seenAt = Time.unscaledTime; }
                if (id != _id && (id == null || Time.unscaledTime - _seenAt > 0.15f)) Enter(id);
                Pointer.Stay = _id == "give" && Settings.Letter.Index == 0;
                if (_id == null || _items.Count == 0) return;
                Item i = _items[_at];
                if (i.Point != null) Pointer.Rest(i.Point()); else Pointer.Leave();
                bool list = _items.Count > 1;
                // Whether the letter is given can't be undone: a press meant for something else, just as the question comes, isn't the answer.
                if (_id == "give" && Time.unscaledTime - _seenAt < 1.2f && Keys.Pick) return;
                if (Keys.Pick) { if (i.Do != null) i.Do(); else Tell.Now(Focused()); }
                else if (_back != null && (Keys.Down(KeyCode.Backspace) || Keys.Down(KeyCode.Escape))) _back();
                else if (_back == null && Keys.Down(KeyCode.Backspace)) Tell.Now("Nothing to go back to here.");
                else if (Keys.Down(KeyCode.DownArrow)) Move(1);
                else if (Keys.Down(KeyCode.UpArrow)) Move(-1);
                else if (Keys.Down(KeyCode.LeftArrow)) { if (i.Adjust != null) i.Adjust(-1); else Move(-1); }
                else if (Keys.Down(KeyCode.RightArrow)) { if (i.Adjust != null) i.Adjust(1); else Move(1); }
                else if (list && Keys.Down(KeyCode.Home)) { _at = 0; Tell.Now(Focused()); }
                else if (list && Keys.Down(KeyCode.End)) { _at = _items.Count - 1; Tell.Now(Focused()); }
            }
            catch (Exception e) { Plugin.Log.LogError("Menus: " + e); }
        }

        private static void Move(int by) { _at = (_at + by + _items.Count) % _items.Count; Tell.Now(Focused()); }

        public static string Focused()
        {
            if (_items.Count == 0) return "";
            string s = _items[_at].Say();
            return _items.Count > 1 ? Tell.Stop(s) + " " + (_at + 1) + " of " + _items.Count + "." : s;
        }
        public static string Look() { return _items.Count == 0 ? Picture : _items[_at].Look?.Invoke() ?? Picture; }

        private static void Enter(string id)
        {
            if (_id != null) Places[_id] = _at;
            bool again = id != null && Places.ContainsKey(id), pause = id == "pause" || id == "confirm";
            _id = id; _items = new List<Item>(); _back = null; Intro = Picture = null; _asked = null; Pointer.Leave();
            if (id == null) return;
            Build(id);
            if (_items.Count == 0) { _id = null; return; }
            _at = again && !pause ? Mathf.Min(Places[id], _items.Count - 1) : 0;
            string said = (again && !pause ? "" : Controls.F(Intro) + " ") + (_items.Count > 1 || again || pause ? Focused() : "");
            if (pause || again) Tell.Now(said); else Tell.Queue(said);
        }

        // ---- Which screen is up ----

        private static T Field<T>(object o, string name) { return (T)AccessTools.Field(o.GetType(), name).GetValue(o); }

        private static string Detect()
        {
            EscapeMenu m = EscapeMenu.Instance;
            if (m != null)
            {
                bool quit = Field<GameObject>(m, "quitCanvas").activeSelf, sure = Field<GameObject>(m, "confirmationCanvas").activeSelf;
                if (!quit && !sure) { Used.Remove("pause"); Used.Remove("confirm"); }
                else { string id = quit ? "pause" : "confirm"; return Used.Contains(id) ? null : id; }
            }
            if (_start != null && World.Scene == "startScene") return Fresh("title");
            if (World.Scene == "creditScene") return Fresh("credits");
            if (_write != null)
            {
                if (Used.Contains("done")) return null;
                int step = Step();
                return step >= 0 ? "write" + step : _write.nextSceneText.activeInHierarchy ? "written" : null;
            }
            if (_pick != null && _pick.gameObject.activeInHierarchy) return Field<Array>(_pick, "gems") == null || Field<bool>(_pick, "hasClicked") ? null : "favourite";
            if (World.Player != null) { Gem g = Card; return g == null ? null : Fresh("card" + World.Gems.IndexOf(g)); }
            if (_give != null && Field<bool>(_give, "hasStarted")) return Settings.Letter.Index == 1 && Used.Contains("give") ? null : Fresh("give");
            if (_reply != null && ReplyShown) return Fresh("reply");
            if (_end != null && World.Since > 0.5f) return Fresh("ending");
            return null;
        }

        internal static void Left() { if (_write != null) Used.Add("done"); }
        private static string Fresh(string id) { return Used.Contains(id) ? null : id; }

        // The gem shown up close after picking it up.
        internal static Gem Card => World.Gems.FirstOrDefault(g => g != null && g.gemCamera != null && g.gemCamera.activeInHierarchy && !OnceEach.Done.Contains(g.GetInstanceID()));

        // The part of the letter that waits for a choice.
        private static int Step()
        {
            for (int i = 0; i < _write.LetterOptions.Length; i++)
                if (_write.LetterOptions[i].activeInHierarchy && _write.LetterOptions[i].GetComponentInChildren<LetterOptionUI>().buttons[0].gameObject.activeSelf) return i;
            return -1;
        }

        // ---- What each screen holds ----

        private static void Build(string id)
        {
            switch (id)
            {
                case "pause": Pause(); break;
                case "confirm": Confirm(); break;
                case "title": Title(); break;
                case "credits": Credits(); break;
                case "written": Written(); break;
                case "favourite": Favourite(); break;
                case "give": Give(); break;
                case "reply": Reply(); break;
                case "ending": Ending(); break;
                default: if (id.StartsWith("write")) Write(id[5] - '0'); else ShowCard(Card); break;
            }
        }

        // Presses one of the game's own buttons, once.
        private static void Press(GameObject button, string used) { if (used != null) Used.Add(used); ExecuteEvents.Execute(button, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler); }
        private static Button Calls(string method) { return Resources.FindObjectsOfTypeAll<Button>().FirstOrDefault(b => b.gameObject.scene.IsValid() && Enumerable.Range(0, b.onClick.GetPersistentEventCount()).Any(i => b.onClick.GetPersistentMethodName(i) == method)); }

        private static void Pause()
        {
            EscapeMenu m = EscapeMenu.Instance;
            Intro = "Game menu, paused. Volume settings.";
            _items.Add(Volume("Music", Field<Slider>(m, "musicVolumeSlider")));
            _items.Add(Volume("Sound effects", Field<Slider>(m, "sfxVolumeSlider")));
            _items.Add(new Item("Quit", () => Leave("pause", "OpenQuitConfirmation")));
            _items.Add(new Item("Back to the game", () => Leave("pause", "DismissQuit", "Back to the game.")));
            _back = () => Leave("pause", "DismissQuit", "Back to the game.");
        }

        private static Item Volume(string name, Slider s)
        {
            string Percent() { return Mathf.RoundToInt(s.value * 100f) + " percent"; }
            return new Item(() => name + " volume, " + Percent()) { Adjust = by => { s.value = Mathf.Round(s.value * 10f + by) / 10f; Tell.Now(Percent()); } };
        }

        private static void Confirm()
        {
            Intro = "Are you sure you'd like to go?";
            _items.Add(new Item("Goodbye: closes the game. The game doesn't save, so next time it starts again from the first day", () => Leave("confirm", "QuitGame", "Goodbye.")));
            _items.Add(new Item("Keep playing", () => Leave("confirm", "DismissConfirmation", "Back to the game.")));
            _back = () => Leave("confirm", "DismissConfirmation", "Back to the game.");
        }

        private static void Leave(string id, string method, string say = null) { if (say != null) Tell.Now(say); Press(Calls(method).gameObject, id); }

        private static void Title()
        {
            Picture = Texts.Title;
            Intro = "Summer Gems. " + (Settings.Scenes.On ? Texts.Title + " " : "") + "{choose}, {pick} chooses. {help}: help. {settings}: mod settings.";
            _items.Add(new Item("Start", () => Press(Calls("StartGame").gameObject, "title")));
            _items.Add(new Item("Credits", () => Press(Calls("CreditScene").gameObject, "title")));
            _items.Add(new Item("Quit", () => { Tell.Now("Goodbye."); Press(Calls("Quit").gameObject, "title"); }));
        }

        private static void Credits()
        {
            Picture = Texts.Credits; Intro = "Credits.";
            TMP_Text t = FindObjectsOfType<TMP_Text>().FirstOrDefault(x => x.name == "Credits");
            if (t != null) foreach (string line in t.text.Split('\n').Select(Tell.Plain).Where(x => x.Length > 0)) _items.Add(new Item(line));
            _items.Add(new Item("3 of Cups"));
            _back = () => Press(Calls("StartScreen").gameObject, "credits");
            _items.Add(new Item("Back", _back));
        }

        // The letter: two choices of mood, each with a word and a picture. What Mara then writes is read out.
        private static void Write(int step)
        {
            LetterOptionUI ui = _write.LetterOptions[step].GetComponentInChildren<LetterOptionUI>();
            Picture = Texts.Book;
            Intro = step == 0 ? "Day " + World.Day + ", evening. " + (Settings.Scenes.On && World.Day == 1 ? Texts.Book + " " : "") + "Mara writes a letter to Leo. How does it begin? {choose}, {pick} chooses."
                              : "Mara writes: " + Added() + " How does it go on?";
            for (int n = 0; n < 2; n++)
            {
                LetterOption o = n == 0 ? ui.letterOptionA : ui.letterOptionB; LetterOptionButton b = ui.buttons[n];
                _items.Add(new Item(o.Keyword + ", with a picture of " + Texts.Picture(o.Icon.name), Pointer.Click) { Point = () => OnScreen(b.gameObject) });
            }
            if (step > 0) _items.Add(new Item(() => "The letter so far: " + Soft(Page())));
            if (_write.nextSceneText.activeInHierarchy) _items.Add(DoneItem("Done: ends the letter now, " + (step == 0 ? "with nothing written" : "as it is")));   // the third evening shows its tick from the start
        }

        private static void Written()
        {
            Picture = Texts.Book;
            Intro = "Mara writes: " + Added() + " The letter is finished.";
            _items.Add(DoneItem("Done"));
            _items.Add(new Item(() => "The whole letter: " + Soft(Page())));
        }

        private static Item DoneItem(string say)
        {
            DoneWriting d = _write.nextSceneText.GetComponentInChildren<DoneWriting>();
            return new Item(say, Pointer.Click) { Point = () => OnScreen(d.gameObject) };
        }

        // Both parts are written on the same page.
        private static string Page() { return _write.LetterOptions[0].GetComponentInChildren<LetterOptionUI>(true).text.text; }
        private static string _page = "";
        private static string Added() { string p = Page(), n = p.StartsWith(_page) ? p.Substring(_page.Length) : p; _page = p; return Soft(n); }

        private static Vector3 OnScreen(GameObject o)
        {
            Camera c = FindObjectOfType<LetterEventSystem>().GetComponent<Camera>(); Collider hit = o.GetComponentInChildren<Collider>();
            return c.WorldToScreenPoint(hit != null ? hit.bounds.center : o.transform.position);
        }

        private static void ShowCard(Gem g)
        {
            if (g == null) return;
            string model = World.Model(g), id = _id;
            TMP_Text t = g.gemCamera.GetComponentInChildren<TextMeshProUGUI>(true); EventTrigger tick = g.gemCamera.GetComponentInChildren<EventTrigger>(true);
            Picture = Texts.GemLook(model);
            Intro = "You hold the " + Texts.GemName(model) + ". " + (Settings.Scenes.On ? Picture + " " : "") + "Mara thinks: " + Tell.Stop(Tell.Plain(t.text)) + " {pick}: put it away.";
            _items.Add(new Item(() => Controls.F(Intro), () => Press(tick.gameObject, id)));
        }

        private static void Favourite()
        {
            Picture = "The three gems you found today turn slowly side by side in front of the beach.";
            Intro = "Pick your favourite of today's three gems. {choose}, {pick} chooses.";
            for (int n = 0; n < 3; n++)
            {
                int i = n; string model = _pick.gemsGO[i].GetComponentInChildren<GemVisuals>(true).name;
                _items.Add(new Item(() => Cap(Texts.GemName(model)) + ". " + Tell.Plain(_pick.texts[i].text), () => { Tell.Now("You keep the " + Texts.GemName(model) + "."); Pointer.Click(); })
                { Look = () => Texts.GemLook(model), Point = () => _pick.cam.ViewportToScreenPoint(new Vector3(0.2f + 0.3f * i, 0.5f, 1f)) });
            }
        }

        private static void Give()
        {
            bool waits = Settings.Letter.Index == 0;
            Picture = "Your letter, a white envelope with a red heart, floats above Mara's head.";
            Intro = Picture + (waits ? " It waits for you." : " It will fade away in about five seconds.") + " Give it to Leo?";
            // The game keeps the letter from fading for as long as the pointer is on it.
            Func<Vector3> at = () => Camera.main.WorldToScreenPoint(_give.transform.position);
            _items.Add(new Item("Give Leo the letter", () => { Used.Add("asked"); _asked = "give"; Pointer.Rest(at()); Pointer.Click(); }) { Point = () => waits || _asked == "give" ? at() : new Vector3(-5000f, -5000f, 0f) });
            _items.Add(new Item("Keep it, and let it fade away", () => { Tell.Now("You wait. The letter begins to fade."); Used.Add("give"); }) { Point = () => waits ? at() : new Vector3(-5000f, -5000f, 0f) });
        }

        private static void Reply()
        {
            string[] lines = Paragraphs(_reply.letterText.text);
            Picture = "Leo's letter, written on brown paper, with a tick at the bottom to close it. Behind it lies the bay at night.";
            Intro = "Leo has given you a letter too. " + Soft(_reply.letterText.text);
            Button b = _reply.GetComponentInChildren<Button>(true);
            _items.Add(new Item("Done: closes the letter. Go down to read it line by line", () => Press(b.gameObject, "reply")));
            foreach (string l in lines) _items.Add(new Item(l));
        }

        private static void Ending()
        {
            Picture = Texts.Ending;
            Intro = "The end of the summer. " + (Settings.Scenes.On ? Texts.Ending + " " : "") + "Leo's last letter: " + Soft(_end.letterText.text);
            bool[] has = PickedUpGemsManager.GetLetterStates();
            for (int n = 0; n < _end.tabs.Length; n++)
            {
                int i = n; string name = i == 3 ? "Leo's last letter" : "Leo's letter from night " + (i + 1);
                bool there = i < has.Length && has[i];
                _items.Add(there ? new Item(() => name + (_ending == i.ToString() || (_ending == null && i == 3) ? ", open" : ""), () =>
                {
                    ExecuteEvents.Execute(_end.tabs[i].gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
                    _ending = i.ToString(); Tell.Now(Soft(_end.letterText.text));
                }) : new Item(name + ": empty, because you kept your own letter that night"));
            }
            Transform[] holders = Field<Transform[]>(FindObjectOfType<EndingScene>(), "gemHolders");
            for (int n = 0; n < holders.Length; n++)
            {
                Transform h = holders[n].childCount > 0 ? holders[n].GetChild(holders[n].childCount - 1) : null; if (h == null) continue;
                string model = h.name; GemVisuals v = h.GetComponent<GemVisuals>();
                _items.Add(new Item("Your gem from day " + (n + 1) + ": " + Texts.GemName(model) + (v != null ? ". " + v.description : "")) { Look = () => Texts.GemLook(model) });
            }
            _items.Add(new Item("Goodbye", () => { Tell.Now("Goodbye."); Press(Calls("Goodbye").gameObject, "ending"); }));
        }

        private static string Cap(string s) { return char.ToUpperInvariant(s[0]) + s.Substring(1); }
        private static string[] Paragraphs(string s) { return s.Split('\n').Select(Tell.Plain).Where(x => x.Length > 0).ToArray(); }
        private static string Soft(string s) { return string.Join(" ", Paragraphs(s).Select(Tell.Stop).ToArray()); }
    }

    // The letter is finished when the game leaves for the night, not when "Done" was pressed: a click can get lost.
    [HarmonyPatch(typeof(LoadNextScene), "Invoke")]
    internal static class Leaving { private static void Postfix() { Menus.Left(); } }

    // Clicking a gem's tick twice counts the gem twice, and the day then ends before all three are found. Once is enough.
    [HarmonyPatch(typeof(Gem), "OnGemFinishedPickup")]
    internal static class OnceEach
    {
        internal static readonly HashSet<int> Done = new HashSet<int>();
        private static bool Prefix(Gem __instance) { return Done.Add(__instance.GetInstanceID()); }
    }

    [HarmonyPatch(typeof(NightLetterUI), "Show")]
    internal static class ReplyPatch { private static void Postfix() { Menus.ReplyShown = true; } }
}
