using System;
using System.Linq;
using SummerGemsAccess.Speech;
using UnityEngine;

namespace SummerGemsAccess
{
    // The mod's keys that work everywhere. The rest are read by the part that owns them.
    internal class Keys : MonoBehaviour
    {
        public static bool Down(KeyCode k) { return !SettingsMenu.HoldsKeys && In.Down(k); }
        public static bool Ctrl => In.Held(KeyCode.LeftControl) || In.Held(KeyCode.RightControl);
        public static bool Shift => In.Held(KeyCode.LeftShift) || In.Held(KeyCode.RightShift) || Controls.VirtualShift;
        public static bool Pick => Down(KeyCode.Space) || Down(KeyCode.Return) || Down(KeyCode.KeypadEnter);

        // Both sets work in either layout; the layout decides which names are said.
        public static bool ListNext => Down(KeyCode.PageDown) || Down(KeyCode.Quote);
        public static bool ListPrev => Down(KeyCode.PageUp) || Down(KeyCode.Semicolon);
        public static bool GroupNext => Down(KeyCode.RightBracket) || Down(KeyCode.End);
        public static bool GroupPrev => Down(KeyCode.LeftBracket) || Down(KeyCode.Home);

        private void Update()
        {
            try
            {
                if (Down(KeyCode.R)) Tell.Now(Again());
                else if (Down(KeyCode.H)) Tell.Now(Controls.Help());
                else if (Down(KeyCode.I)) Tell.Now(Controls.F(ToDo()));
                else if (Down(KeyCode.L)) Tell.Now(Around());
                else if (Down(KeyCode.K)) Tell.Now(Look());
                else if (Down(KeyCode.V)) Tell.Now(Controls.F(Where()));
                else if (!World.Walking && (ListNext || ListPrev || Down(KeyCode.G) || (!Menus.Open && (GroupNext || GroupPrev))))
                    Tell.Now(!Menus.Open ? "That only works on the beach." : Menus.Holding ? Controls.F("First put the gem away: {pick}.") : World.OnBeach ? "First leave the menu." : "That only works on the beach.");
                else if (Menus.Film && Down(KeyCode.Escape)) Tell.Now("The game's menu doesn't open during a film. It goes on by itself.");
            }
            catch (Exception e) { Plugin.Log.LogError("Keys: " + e); }
        }

        private static string Again()
        {
            if (Menus.Open) return Menus.Focused();
            if (World.Walking && Guide.On) return Guide.Status();
            return Tell.Last;
        }

        private static string ToDo()
        {
            if (Menus.Open) return Menus.Here;
            if (World.OnBeach)
            {
                int n = World.GemsLeft;
                return "Day " + World.Day + ", on the beach. " + (n == 0 ? "All the gems are picked up. Wait a moment." : (n == 1 ? "1 gem" : n + " gems") + " left to pick up. {list} goes through them; {guide} guides you there; {pick} picks one up.");
            }
            return Story.Now ?? "Nothing to do right now. It goes on by itself.";
        }

        private static string Around()
        {
            if (!World.OnBeach || Menus.Open) return (Menus.Open ? Menus.Picture : null) ?? Story.Now ?? Menus.Picture ?? "Nothing to describe here.";
            string s = Texts.Beach + " You're facing " + World.Facing + ".";
            foreach (Target t in World.Targets.Where(t => t.Group != Group.Gems && t.Group != Group.Distance).OrderBy(t => World.Distance(t.Side)).Take(3)) s += " " + Scanner.Line(t);
            return s;
        }

        private static string Look()
        {
            if (Menus.Open) return Menus.Look() ?? "Nothing more to describe here.";
            if (!World.OnBeach) return Story.Now ?? "Nothing to describe here.";
            Target t = Scanner.Met != null && Scanner.Met.Alive ? Scanner.Met : Scanner.Picked;
            return t == null ? Controls.F("Nothing is picked yet. {list} goes through what's around you. You are ") + Texts.Mara : (t.Look.StartsWith(t.Name) ? "" : char.ToUpperInvariant(t.Name[0]) + t.Name.Substring(1) + ". ") + t.Look;
        }

        private static string Where()
        {
            if (!World.OnBeach || Menus.Open) return Menus.Open ? Menus.Here : Story.Now ?? "";
            Target gem = Scanner.List(Group.Gems).FirstOrDefault();
            Target t = World.Targets.Where(x => x.Group == Group.People || x.Group == Group.Places).OrderBy(x => World.Distance(x.Side)).FirstOrDefault();
            string sea = World.Me.x < 32f ? "close to the water" : World.Me.x > 44f ? "up by the houses" : "in the middle of the beach";
            return char.ToUpperInvariant(sea[0]) + sea.Substring(1) + ", facing " + World.Facing + "." + (t == null ? "" : " Nearest place: " + Scanner.Line(t)) + (gem == null ? "" : " Nearest gem: " + Scanner.Line(gem));
        }
    }
}
