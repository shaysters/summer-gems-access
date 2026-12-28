using System;
using System.Collections.Generic;
using System.Linq;
using SummerGemsAccess.Speech;
using UnityEngine;

namespace SummerGemsAccess
{
    // The list of what's around: gems, people, places to walk to, and things to look at that can't be reached. Next and previous go
    // through one group, nearest first.
    internal class Scanner : MonoBehaviour
    {
        private static readonly string[] Titles = { "Gems", "People", "Places", "Out of reach" };
        private static readonly string[] None = { "No gems left here.", "Nobody here.", "No places here.", "Nothing out of reach." };
        private static int _group;
        private static Target _picked;
        private static List<Target> _order = new List<Target>(); private static float _orderAt = -99f; private static Vector3 _orderFrom;
        // The gem or landmark come to since something was last picked in the list: what the describe key is then about.
        public static Target Met;

        public static Target Picked => _picked != null && _picked.Alive && World.Targets.Contains(_picked) ? _picked : null;
        public static void Reset() { _picked = Met = null; _group = 0; _orderAt = -99f; }

        public static List<Target> List(Group g) { return World.Targets.Where(t => t.Group == g && t.Alive).OrderBy(t => World.Distance(t.Side)).ToList(); }

        private void Update()
        {
            try
            {
                if (!World.Walking) return;
                if (Keys.ListNext) Move(1);
                else if (Keys.ListPrev) Move(-1);
                else if (Keys.GroupNext) Turn(1);
                else if (Keys.GroupPrev) Turn(-1);
            }
            catch (Exception e) { Plugin.Log.LogError("Scanner: " + e); }
        }

        // The order stays as it is while someone goes through the list, so walking can't make it skip or repeat. Standing still,
        // it stays however long they listen or think: only after walking on does the list begin again at the nearest.
        private static void Move(int by)
        {
            bool fresh = (Time.unscaledTime - _orderAt > 8f && World.Distance(_orderFrom) > 3f) || _order.Any(t => !t.Alive) || _order.Count == 0 || (int)_order[0].Group != _group;
            if (fresh) { _order = List((Group)_group); _orderFrom = World.Me; }
            _orderAt = Time.unscaledTime; Met = null;
            if (_order.Count == 0) { _picked = null; Tell.Now(None[_group]); return; }
            int at = _picked == null ? -1 : _order.IndexOf(_picked);
            at = at < 0 ? (by > 0 ? 0 : _order.Count - 1) : fresh && by > 0 && _order[0] != _picked ? 0 : (at + by + _order.Count) % _order.Count;
            _picked = _order[at];
            Tell.Now(Line(_picked) + Way(_picked) + " " + (at + 1) + " of " + _order.Count + ".");
        }

        private static void Turn(int by)
        {
            _group = (_group + by + Titles.Length) % Titles.Length;
            _order = List((Group)_group); _orderFrom = World.Me; Met = null; _orderAt = Time.unscaledTime; _picked = _order.FirstOrDefault();
            Tell.Now(Titles[_group] + (_picked == null ? ". " + None[_group] : ", " + _order.Count + ". " + Line(_picked) + Way(_picked)));
        }

        public static string Line(Target t) { string n = t.Name; return char.ToUpperInvariant(n[0]) + n.Substring(1) + ", " + World.Where(t) + "."; }

        internal static string Way(Target t) { return t.Group == Group.Distance ? "" : World.Nearest(t) ? " You can't get closer." : Guide.Starts(t); }

        // For the guide: what's picked, or the nearest gem.
        public static Target Goal() { return Picked ?? (_picked = List(Group.Gems).FirstOrDefault()); }
    }
}
