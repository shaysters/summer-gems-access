using System;
using System.Collections.Generic;
using System.Linq;
using SummerGemsAccess.Speech;
using UnityEngine;

namespace SummerGemsAccess
{
    // Leads the player, who does the walking. A beacon sounds from the direction of the next point of a checked route,
    // and the way to push is said each time it changes. The view swings round behind Mara by itself, so walking toward
    // the beacon always ends up as walking forward. Auto-walk follows the same route by itself, until the player walks.
    internal class Guide : MonoBehaviour
    {
        public static Target Target { get; private set; }
        public static bool On => Target != null;
        public static List<Vector3> Way { get; private set; }
        public static Vector3? Next => Way != null && _at < Way.Count ? Way[_at] : (Vector3?)null;

        private static int _at, _eighth = -1;
        private static float _beepAt, _planAt, _saidAt, _wrongSince;
        private static bool _wasLined, _far;
        private static Vector3 _stood; private static float _stoodAt;

        private static readonly string[] Push = { "Forward", "Forward and right", "Right", "Back and right", "Back", "Back and left", "Left", "Forward and left" };

        // Mara's own movement is never touched: the guide only speaks and sounds. A gem that she runs past after hearing
        // that it's in reach is led back to.
        public static Target Reached { get; private set; } private static Target _reached; private static float _reachedAt = -9f, _pastAt = -9f;   // just after "Past it", g means "lead me there", not "off"
        public static bool Returning => _reached != null || Time.time - _pastAt < 1f;   // "Past it" says it instead
        public static bool JustArrived => Time.time - _reachedAt < 1.2f;
        private static void Past()
        {
            if (_reached == null || On) { _reached = null; return; }
            if (_reached.Gem == null || !_reached.Alive || Time.time - _reachedAt > 3f) { _reached = null; return; }
            if (!World.OnBeach || Time.time - _reachedAt < 0.3f || _reached.Gem.GetComponent<Interactable>().canInteract) return;
            if (Scanner.Picked != null && Scanner.Picked != _reached) { _reached = null; return; }   // on to something else already
            Target t = _reached; _reached = null; _pastAt = Time.time; Target = t; _eighth = -1; _turn = 0f; _near = true;
            if (!Plan()) { Stop(null); return; }
            _far = false; string s = Say(); _saidAt = Time.time + 0.6f; Tell.Now(Unasked("Past it.", s));
        }

        // The view turns with her while a push is held, and a word is heard and followed about half a second late. So the
        // word is for where the next point will be by then; otherwise she turns too far, and back, and round in a loop.
        internal static float Lead = 0.5f;
        private static float _turn, _lastB; private static Vector3 _lastAim;
        private static void Turning(Vector3 aim, float b)
        {
            if (aim != _lastAim || Time.deltaTime <= 0f) _lastAim = aim;
            else _turn = Mathf.Lerp(_turn, Mathf.DeltaAngle(_lastB, b) / Time.deltaTime, 1f - Mathf.Exp(-Time.deltaTime / 0.08f));
            _lastB = b;
        }
        private static float Soon(float b) { return b + Mathf.Clamp(_turn * Lead, -60f, 60f); }

        private void Update()
        {
            try
            {
                if (World.Walking && Keys.Down(KeyCode.G) && Keys.Shift) { if (Other != null) Begin(Other, true); else if (Auto) Stop("Auto-walk off."); else Begin(On ? Target : Scanner.Goal(), true); }
                else if (World.Walking && Keys.Down(KeyCode.G)) { if (Other != null) Begin(Other); else if (Auto) Stop("Auto-walk off."); else if (On && Time.time - _pastAt < 3f) { _pastAt = -9f; Tell.Now(Status()); } else if (On) Stop("Guide off."); else Begin(Scanner.Goal()); }
                else if (World.Walking && On && Keys.Down(KeyCode.Backspace)) Stop(Auto ? "Auto-walk off." : "Guide off.");
                else if (World.Walking && Keys.Down(KeyCode.Backspace)) Tell.Now("The guide is already off.");
                Past();
                if (!On) return;
                if (!Target.Alive || (Auto && !World.OnBeach)) { Stop(null); return; }
                // A gem was picked up on the way: the guide goes on from there afterwards.
                if (!World.OnBeach) { _away = true; return; }
                if (_away) { _away = false; _eighth = -1; if (!Plan()) { Stop("No way to " + The(Target) + " from here."); return; } }
                if (World.Walking) Follow();
            }
            catch (Exception e) { Plugin.Log.LogError("Guide: " + e); Stop(null); }
        }

        private static float _nearAt = -9f;
        private static bool _told;      // the one hint, the first time
        private static bool _away, _near;   // _near: "Nearly there" was said
        // Something else was chosen in the list since the guide began: the key then leads there, rather than turning it off.
        private static Target Other => On && Scanner.Picked != null && Scanner.Picked != Target ? Scanner.Picked : null;

        public static bool Auto { get; private set; }
        private static bool _pushedBefore;
        // Only a new push takes over, not one still held from before auto-walk began.
        public static bool TakesOver(Vector2 push)
        {
            if (push.sqrMagnitude <= 0.05f) { _pushedBefore = false; return false; }
            return !_pushedBefore;
        }
        private static int _stuck;
        // The push that leads to the next point, as a stick would give it.
        public static Vector2 Steer()
        {
            if (Next == null) return Vector2.zero;
            float b = World.Bearing(Next.Value) * Mathf.Deg2Rad; return new Vector2(Mathf.Sin(b), Mathf.Cos(b));
        }
        // The player walks: from here on the guide only leads.
        public static void TakeOver() { Auto = false; _eighth = -1; Tell.Now("You walk, guide on. " + Say()); _saidAt = Time.time + 0.8f; }   // so the next direction doesn't cut this off at once

        public static void Begin(Target t, bool auto = false)
        {
            if (t == null) { Tell.Now(World.GemsLeft == 0 ? "No gems left here." : "Nothing to guide to."); return; }
            if (!Ground.Ready) { Tell.Now("Still looking over the beach. Try again in a moment."); return; }
            _pastAt = -9f; Ground.Forgive(); Target = t; Auto = false; _stuck = 0; _blocked = Vector3.zero; Tried.Clear(); _near = false; _away = false; _pushedBefore = true; _nearAt = -9f; _turn = 0f; _eighth = -1;
            if (There()) { Target = null; Tell.Now(Arrived(t)); return; }
            if (!Plan()) { Stop("No way to " + The(t) + " from here."); return; }
            _near = t.Gem != null && World.Distance(t.Position) < 6.5f;   // the first line says how close it is
            _far = t.Group == Group.Distance;
            Auto = auto; if (auto) { Tell.Now("Walking to " + The(t) + ", " + World.Metres(Left()) + (_far ? " to walk, as close as you can get." : t.Beyond ? " to walk. The beach ends before " + It(t) + "." : " to walk.")); return; }
            Tell.Now("Guide to " + The(t) + ", " + World.Metres(Left()) + (_far ? " to walk, as close as you can get" : t.Beyond ? " to walk. The beach ends before " + It(t) : " to walk") + ". " + (_told || Settings.Words.Index == 0 ? "" : "Follow each new direction as soon as you hear it. ") + Say()); _told = true;
        }

        public static void Stop(string say) { Target = null; Way = null; Auto = false; _eighth = -1; if (say != null) Tell.Now(say); }

        public static string The(Target t) { return t.Name == "Leo" ? "Leo" : "the " + t.Name; }

        private static bool Plan(List<Vector3> way = null)
        {
            Way = way ?? Ground.Route(World.Feet, Target.Position, Going); _at = 1; _detour = false; _planAt = Time.time; _beepAt = 0; _wrongSince = 0; _wasLined = false; _stood = World.Me; _stoodAt = Time.time;
            return Way != null;
        }

        // A gem: when the game offers to pick it up. A place: close by. The distance: at the end of the way.
        private static bool There()
        {
            if (Target.Gem != null) { Interactable i = Target.Gem.GetComponent<Interactable>(); return i != null && i.canInteract; }
            if (Target.Group != Group.Distance && World.Distance(Target.Side) < (Target.Beyond ? Target.Gap + 1.5f : Target.Near)) return true;
            return Way != null && _at >= Way.Count;
        }

        private static string It(Target t) { return t.Many ? "them" : "it"; }

        private static string Arrived(Target t)
        {
            if (t.Gem != null) return Texts.InReach(t.Name);
            if (t.Beyond) return "As close as you can get: the beach ends here. The " + t.Name + (t.Many ? " are " : " is ") + World.Where(t) + ", only to look at.";
            if (t.Group == Group.Distance) return "This is as close as you can get to " + The(t) + ". It's " + World.Where(t) + ".";
            return "You've reached " + The(t) + ". It's ".Replace("It's", t.Group == Group.People ? "He's" : t.Many ? "They're" : "It's") + World.Way(t.Side) + (t.Group == Group.People ? ", enjoying the view." : ".");
        }

        private static float Left() { return Length(Way, _at); }
        private static float Length(List<Vector3> way, int at)
        {
            float d = 0; Vector3 last = World.Feet;
            for (int i = at; i < way.Count; i++) { d += World.Flat(way[i] - last).magnitude; last = way[i]; }
            return d;
        }
        private static float _lookedAt;      // when a shorter way was last looked for
        private static Vector3 _blocked; private static readonly List<float> Tried = new List<float>();   // where something was in the way, and which ways were tried there
        private static bool _detour;          // the next point leads out of a tight spot, and mustn't be cut short

        // Blocked again at the same spot: out in a direction that's really free and hasn't been tried, whichever is shortest from there.
        private static bool WayOut(Vector3 me)
        {
            List<Vector3> best = null; float cost = float.MaxValue, turn = 0;
            for (int i = 0; i < 8; i++)
            {
                float h = World.Yaw + i * 45f; if (Tried.Any(x => Mathf.Abs(Mathf.DeltaAngle(x, h)) < 30f)) continue;
                Vector3 way = Quaternion.Euler(0, h, 0) * Vector3.forward; float free = Ground.Free(me, way) - 0.1f; if (free < 0.8f) continue;
                Vector3 to = me + way * free; List<Vector3> on = Ground.Route(to, Target.Position); if (on == null || World.Flat(on[0] - to).magnitude > 0.8f) continue;
                float c = World.Flat(on[0] - me).magnitude; for (int k = 1; k < on.Count; k++) c += World.Flat(on[k] - on[k - 1]).magnitude;
                if (c < cost) { cost = c; best = on; turn = h; }
            }
            if (best == null) { Tried.Clear(); return false; }
            Tried.Add(turn); best.Insert(0, me); Plan(best); _detour = true; return true;
        }

        private static Vector3 Going { get { Vector3 v = World.Flat(World.Player.Velocity.velocity); return v.magnitude > 2f ? v : Vector3.zero; } }

        // By the time a turn is heard and made, she's further on: is the next piece open from there?
        internal static float Early = 0.4f;
        private static bool Opens(Vector3 me, Vector3 next)
        {
            Vector3 then = me + Going * Early;
            return then != me && Ground.Clear(me, then, 1) && Ground.Clear(then, next);
        }

        // Set to give directions only when asked, the guide still says that something is near, but not which way.
        private static string Unasked(string what, string push) { return Settings.Words.Index == 1 ? what + " " + push : what; }

        // Is the word said last no longer right?
        private static bool Wrong(float b)
        {
            if (_eighth < 0) return true;
            float d = Mathf.DeltaAngle(_eighth * 45f, b);
            return d > (_eighth == 3 ? 75f : 32f) || d < (_eighth == 5 ? -75f : -32f);
        }

        // Which way to push now: "Forward and right."
        private static string Say()
        {
            if (Next == null) return "";
            float b = Soon(World.Bearing(Next.Value)); int was = _eighth; _eighth = World.Eighth(b); _saidAt = Time.time;
            // Never straight back: running toward the view, it flips from side to side. To one side it comes round evenly.
            if (_eighth == 4) _eighth = was == 3 || was == 5 ? was : b >= 0 ? 3 : 5;
            return Push[_eighth] + ".";
        }

        public static string Status()
        {
            if (Way == null) return "";
            if (Auto) return "Walking to " + The(Target) + ", " + World.Metres(Left()) + " to go.";
            return Say() + Ahead() + " " + World.Metres(Left()) + " to walk to " + The(Target) + ".";
        }

        // How far to the next real turn, and which way it goes: " Then right in 12 metres."
        private static string Ahead()
        {
            if (Way == null || _at + 1 >= Way.Count) return "";
            float d = World.Flat(Way[_at] - World.Feet).magnitude, turn = Mathf.DeltaAngle(World.Heading(Way[_at] - World.Feet), World.Heading(Way[_at + 1] - Way[_at]));
            if (Mathf.Abs(turn) < 25f || d < 1.5f) return "";
            return " Then " + (Mathf.Abs(turn) > 110f ? "sharply " : Mathf.Abs(turn) < 60f ? "a little " : "") + (turn > 0 ? "right" : "left") + " in " + World.Metres(d) + ".";
        }

        // For the list: where the way begins, when that's clearly not the direction the thing itself lies in.
        public static string Starts(Target t)
        {
            if (!Ground.Ready || World.Distance(t.Side) < Mathf.Max(5f, t.Near + 1f)) return "";
            List<Vector3> way = Ground.Route(World.Feet, t.Position); if (way == null) return "";
            int k = 1; while (k < way.Count - 1 && World.Flat(way[k] - World.Feet).magnitude < 1.5f) k++;
            if (k >= way.Count || World.Flat(way[k] - World.Feet).magnitude < 1.5f) return "";
            float off = Mathf.Abs(Mathf.DeltaAngle(World.Heading(way[k] - World.Feet), World.Heading(t.Side - World.Me)));
            return off < 50f ? "" : " The way there starts " + (Settings.Directions.Index == 1 ? "at " : Settings.Directions.Index == 2 ? "to the " : "") + World.Way(way[k]) + ".";
        }

        private static void Follow()
        {
            if (There())
            {
                Target t = Target; Sounds.Arrive(); Reached = Scanner.Met = t; _reached = Auto ? null : t; _reachedAt = Time.time;
                Stop(null); Tell.Now(Arrived(t)); return;
            }
            if (Next == null) { if (Time.time - _planAt > 1f && !Plan()) Stop("No way to " + The(Target) + " from here."); return; }
            Vector3 me = World.Feet, aim = Way[_at], from = Way[_at - 1], leg = World.Flat(aim - from);
            float gap = World.Flat(aim - me).magnitude;
            Vector3 gone = World.Flat(me - from);
            float along = leg.magnitude < 0.1f ? 1f : Vector3.Dot(gone, leg.normalized) / leg.magnitude;
            float aside = leg.magnitude < 0.1f ? 0f : Mathf.Abs(Vector3.Cross(leg.normalized, gone).y);
            bool last = _at == Way.Count - 1;
            // Corners are cut as soon as the next piece is open from here. Close to it, or past it,
            // it's enough that the next piece can be walked at all. If it can't, the corner leads round something, and counting
            // it as reached would lead straight into that thing.
            if (gap < (last ? (_far ? 1.2f : 0.6f) : _detour ? 0.6f : 0.4f) || (!last && !_detour && (gap < 3f || along >= 1f) && Ground.Clear(me, Way[_at + 1], 1)) || (!last && !_detour && !Auto && Opens(me, Way[_at + 1])) || (last && along >= 1f && aside < 1.5f) || (!last && !_detour && Ground.Clear(me, Way[_at + 1])))
            {
                _at++; _detour = false; _beepAt = 0; _wasLined = false;
                if (Next != null) { if (!Auto) Sounds.Point(); aim = Next.Value; } else return;
            }
            // Wide of the way, or past it: a new way from here, once nothing straight leads there.
            else if ((aside > 2f || along < -0.3f) && Time.time - _planAt > 1f && !Ground.Clear(me, aim)) { Plan(); if (Way == null) Stop("No way to " + The(Target) + " from here."); return; }

            // Past a corner, or beside the way: there may be a shorter way now than back to that corner.
            else if (!_detour && (aside > 2f || along < -0.3f || along >= 1f) && Time.time - _planAt > 1f && Time.time - _lookedAt > 1f)
            {
                _lookedAt = Time.time; List<Vector3> way = Ground.Route(me, Target.Position, Going);
                if (way != null && Length(way, 1) < Left() + (along >= 1f ? 1f : -1.5f)) { Plan(way); return; }
            }

            float b = World.Bearing(aim); Turning(aim, b);
            // A gem is passed in less than a second at a run, so its coming is said while there's still time to stop.
            if (!Auto && !_near && Target.Gem != null && World.Distance(Target.Position) < 6.5f && Left() < 8f) { _near = true; _nearAt = Time.time; string s = Say(); Tell.Now((Settings.Words.Index == 1 ? s + " " : "") + "Nearly there."); }
            // Walking the right way and not getting anywhere: something is in the way. Another way is found, and said.
            Vector2 want = WalkInput.Wanted;
            if (want.magnitude < 0.5f || World.Flat(World.Me - _stood).magnitude > 0.7f) { _stood = World.Me; _stoodAt = Time.time; }
            else if (Time.time - _stoodAt > 1f)
            {
                _stoodAt = Time.time;
                float push = Mathf.Atan2(want.x, want.y) * Mathf.Rad2Deg;
                if (Mathf.Abs(Mathf.DeltaAngle(push, b)) < 50f)
                {
                    bool again = World.Flat(me - _blocked).magnitude < 1.5f; if (!again) { _blocked = me; Tried.Clear(); }
                    Tried.Add(World.Yaw + push);
                    Ground.Avoid(me + Quaternion.Euler(0, World.Yaw + push, 0) * Vector3.forward * 0.8f);
                    if (!(again && WayOut(me)) && !Plan()) { Stop("No way to " + The(Target) + " from here."); return; }
                    if (!Auto) Tell.Now("Something is in the way. " + Say());
                    else if (++_stuck > 5) Stop("Auto-walk can't get any further. " + Scanner.Line(Target));
                }
                else Tell.Now(Say());
                return;
            }
            if (Auto) return;
            // The words change only when the direction is clearly another one, and not for a passing swing of the view.
            if (Wrong(Soon(b))) { if (_wrongSince == 0) _wrongSince = Time.time; } else _wrongSince = 0;
            if (_wrongSince > 0 && Time.time - _wrongSince > 0.12f && Time.time - _saidAt > 0.5f)
            {
                _wrongSince = 0; string s = Say();
                if (Settings.Words.Index == 1)
                {
                    // What this cuts off is said again after it.
                    // Standing still, there's time: what's being said is finished first.
                    if (want.magnitude < 0.5f) Tell.Queue(s);
                    else Tell.Now(s + (Time.time - _nearAt < 1.5f ? " Nearly there." : "") + Walk.Cut()); _nearAt = -9f;
                }
            }
            bool lined = _eighth == 0;
            if (lined && !_wasLined) _beepAt = 0;
            _wasLined = lined;
            if (Time.time >= _beepAt) { _beepAt = Time.time + Mathf.Lerp(0.3f, 0.9f, Mathf.Clamp01((gap - 2f) / 12f)); Sounds.Beacon(b, _eighth); }
        }
    }
}
